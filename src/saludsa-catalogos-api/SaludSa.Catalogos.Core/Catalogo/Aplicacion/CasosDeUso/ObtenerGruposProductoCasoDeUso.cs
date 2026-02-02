using AutoMapper;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;
using System.Collections.Generic;
using System.Text.Json;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener grupos de productos disponibles según sponsor
/// </summary>
public class ObtenerGruposProductoCasoDeUso : IObtenerGruposProductoCasoDeUso
{
    private readonly IServicioCache _cache;
    private readonly IMapper _mapper;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtenerGruposProductoCasoDeUso(
        IServicioCache cache,
        IMapper mapper,
        ILoggerPort loggerEventGrid)
    {
        _cache = cache;
        _mapper = mapper;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta el caso de uso para obtener grupos de productos filtrados
    /// </summary>
    public async Task<ObtenerGruposProductoResultado> EjecutarAsync(
        ObtenerGruposProductoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Validar que el sponsor existe y está activo
            var validacionSponsor = await ValidarSponsorAsync(request.idSponsor, cancellationToken);
            if (!validacionSponsor.esValido)
            {
                return new ObtenerGruposProductoResultado(
                    Exitoso: false,
                    MensajeError: validacionSponsor.mensaje,
                    Errores: new List<string> { validacionSponsor.mensaje }
                );
            }

            // 2. Obtener planes del sponsor desde caché
            var claveRedis = $"affinity:catalogos:planes:sponsor_id={request.idSponsor}";
            var jsonPlanes = await _cache.ObtenerRawAsync(claveRedis, cancellationToken);

            if (string.IsNullOrEmpty(jsonPlanes))
            {
                return new ObtenerGruposProductoResultado(
                    Exitoso: false,
                    MensajeError: $"No se encontraron planes disponibles para el sponsor {request.idSponsor}",
                    Errores: new List<string> 
                    { 
                        "Los planes no están precargados en caché",
                        "Verifique que el sponsor tenga planes configurados en Affinity"
                    }
                );
            }

            // 3. Parsear y procesar los planes
            var planesArray = JsonSerializer.Deserialize<JsonElement>(jsonPlanes);
            
            if (planesArray.ValueKind != JsonValueKind.Array)
            {
                _loggerEventGrid.Error(
                    "Formato inválido de planes en Redis para Sponsor",
                    null,
                    new Dictionary<string, string> { { "IdSponsor", request.idSponsor.ToString() } });
                return new ObtenerGruposProductoResultado(
                    Exitoso: false,
                    MensajeError: "Error al procesar datos de planes",
                    Errores: new List<string> { "Formato de datos inválido en caché" }
                );
            }

            // 4. Extraer grupos de productos (con filtro opcional por tipoCliente)
            var grupos = ExtraerGruposDeProductos(planesArray, request.tipoCliente);

            // Validar si hay resultados
            if (grupos == null || grupos.Count == 0)
            {
                return new ObtenerGruposProductoResultado(
                    Exitoso: false,
                    MensajeError: "No se encontraron resultados"
                );
            }

            // 5. Construir respuesta
            var respuesta = new ObtenerGruposProductoResponse(
                idSponsor: request.idSponsor,
                NombreSponsor: validacionSponsor.nombreSponsor,
                Grupos: grupos,
                TotalGrupos: grupos.Count
            );

            return new ObtenerGruposProductoResultado(
                Exitoso: true,
                Data: respuesta
            );
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener grupos de productos para Sponsor",
                ex,
                new Dictionary<string, string> { { "IdSponsor", request.idSponsor.ToString() } });

            return new ObtenerGruposProductoResultado(
                Exitoso: false,
                MensajeError: "Error interno al procesar la solicitud",
                Errores: new List<string> { ex.Message }
            );
        }
    }

    /// <summary>
    /// Valida que el sponsor existe y está activo en el sistema
    /// </summary>
    private async Task<(bool esValido, string mensaje, string? nombreSponsor)> ValidarSponsorAsync(
        long sponsorId,
        CancellationToken cancellationToken)
    {
        try
        {
            var empresasArray = await ObtenerEmpresasDesdeCacheAsync(cancellationToken);
            if (empresasArray == null)
                return (false, "Sistema temporalmente no disponible. Intente nuevamente.", null);

            var empresa = BuscarEmpresaPorId(empresasArray.Value, sponsorId);
            if (!empresa.HasValue)
                return (false, $"El sponsor {sponsorId} no existe en el sistema", null);

            var empresaValue = empresa!.Value;
            var errorValidacion = ValidarEstadoYClasificacionSponsor(empresaValue, sponsorId);
            if (errorValidacion != null)
                return (false, errorValidacion, null);

            var nombreSponsor = ObtenerNombreEmpresa(empresaValue);
            return (true, "Sponsor válido", nombreSponsor);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al validar sponsor",
                ex,
                new Dictionary<string, string> { { "SponsorId", sponsorId.ToString() } });
            return (false, "Error al validar sponsor", null);
        }
    }

    private async Task<JsonElement?> ObtenerEmpresasDesdeCacheAsync(CancellationToken cancellationToken)
    {
        var claveEmpresas = "affinity:catalogos:empresas";
        var jsonEmpresas = await _cache.ObtenerRawAsync(claveEmpresas, cancellationToken);

        if (string.IsNullOrEmpty(jsonEmpresas))
        {
            _loggerEventGrid.Warning("Catálogo de empresas no disponible en caché", new Dictionary<string, string>());
            return null;
        }

        return JsonSerializer.Deserialize<JsonElement>(jsonEmpresas);
    }

    private static JsonElement? BuscarEmpresaPorId(JsonElement empresasArray, long sponsorId)
    {
        foreach (var empresa in empresasArray.EnumerateArray())
        {
            if (!empresa.TryGetProperty("id", out var companyId))
                continue;

            var id = ObtenerValorLong(companyId);
            if (id.HasValue && id.Value == sponsorId)
                return empresa;
        }

        return null;
    }

    private static string? ObtenerNombreEmpresa(JsonElement empresa)
    {
        return empresa.TryGetProperty("name", out var nombre) 
            ? nombre.GetString() 
            : null;
    }

    /// <summary>
    /// Extrae y agrupa los productos desde los planes
    /// </summary>
    /// <param name="planesArray">Array de planes desde el caché</param>
    /// <param name="tipoCliente">Filtro opcional: NATURAL, JURIDICO o null para todos</param>
    private List<GrupoProductoDto> ExtraerGruposDeProductos(
        JsonElement planesArray,
        string? tipoCliente = null)
    {
        var gruposDict = new Dictionary<long, GrupoProductoDto>();

        foreach (var plan in planesArray.EnumerateArray())
        {
            try
            {
                var grupo = ProcesarPlanParaGrupo(plan, tipoCliente);
                if (grupo != null)
                {
                    AgregarOActualizarGrupo(gruposDict, grupo);
                }
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Warning(
                    "Error al procesar un plan individual",
                    new Dictionary<string, string>
                    {
                        { "ExceptionMessage", ex.Message },
                        { "ExceptionType", ex.GetType().Name }
                    });
            }
        }

        // Ordenar grupos por el campo Orden y retornar
        return gruposDict.Values
            .OrderBy(g => g.Orden)
            .ThenBy(g => g.Nombre)
            .ToList();
    }

    private GrupoProductoDto? ProcesarPlanParaGrupo(JsonElement plan, string? tipoCliente)
    {
        // Validar que el plan esté activo
        if (!EsPlanActivo(plan))
            return null;

        // Extraer información del grupo de producto usando AutoMapper
        GrupoProductoDto? grupo;
        try
        {
            grupo = _mapper.Map<GrupoProductoDto>(plan);
        }
        catch (AutoMapper.AutoMapperMappingException)
        {
            return null;
        }
        
        if (grupo == null)
            return null;

        // Filtrar por tipoCliente si se especificó
        if (!string.IsNullOrWhiteSpace(tipoCliente) &&
            (string.IsNullOrWhiteSpace(grupo.TipoCliente) ||
             !grupo.TipoCliente.Equals(tipoCliente, StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        return grupo;
    }

    private static void AgregarOActualizarGrupo(
        Dictionary<long, GrupoProductoDto> gruposDict,
        GrupoProductoDto grupo)
    {
        if (gruposDict.TryGetValue(grupo.Id, out var grupoExistente))
        {
            gruposDict[grupo.Id] = grupoExistente with { CantidadProductos = grupoExistente.CantidadProductos + 1 };
        }
        else
        {
            gruposDict[grupo.Id] = grupo with { CantidadProductos = 1 };
        }
    }

    /// <summary>
    /// Verifica si un plan está disponible para formularios (activo)
    /// </summary>
    private static bool EsPlanActivo(JsonElement plan)
    {
        if (plan.TryGetProperty("is_available_for_form", out var isAvailable))
        {
            if (isAvailable.ValueKind == JsonValueKind.True)
                return true;
            if (isAvailable.ValueKind == JsonValueKind.False)
                return false;
                
            // Si es string
            var availableStr = isAvailable.GetString();
            return availableStr != null && availableStr.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        // Si no tiene el campo, asumir que no está disponible
        return false;
    }

    /// <summary>
    /// Valida el estado y clasificación de un sponsor
    /// </summary>
    private static string? ValidarEstadoYClasificacionSponsor(JsonElement empresa, long sponsorId)
    {
        // Verificar que esté activo
        if (empresa.TryGetProperty("status", out var status))
        {
            var estadoStr = status.GetString();
            if (estadoStr != null && !estadoStr.Equals(Constantes.Affinity.StatusActivo, StringComparison.OrdinalIgnoreCase))
            {
                return $"El sponsor {sponsorId} no está activo";
            }
        }

        // Verificar que sea sponsor
        if (empresa.TryGetProperty("classification_id", out var classification))
        {
            var classId = ObtenerValorLong(classification);
            if (!classId.HasValue || classId.Value != Constantes.Affinity.ClassificationIdSponsor)
            {
                return $"La empresa {sponsorId} no es un sponsor válido";
            }
        }

        return null;
    }

    private static long? ObtenerValorLong(JsonElement elemento)
    {
        if (elemento.ValueKind == JsonValueKind.Number)
        {
            if (elemento.TryGetInt64(out var longValue))
            {
                return longValue;
            }

            if (elemento.TryGetDouble(out var doubleValue))
            {
                return (long)doubleValue;
            }
        }

        return null;
    }
}