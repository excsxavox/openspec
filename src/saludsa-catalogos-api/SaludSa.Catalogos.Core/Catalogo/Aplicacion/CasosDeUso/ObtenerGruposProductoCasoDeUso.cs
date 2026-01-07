using AutoMapper;
using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Utilities;
using System.Text.Json;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener grupos de productos disponibles según sponsor
/// </summary>
public class ObtenerGruposProductoCasoDeUso : IObtenerGruposProductoCasoDeUso
{
    private readonly IServicioCache _cache;
    private readonly IMapper _mapper;
    private readonly ILogger<ObtenerGruposProductoCasoDeUso> _logger;

    public ObtenerGruposProductoCasoDeUso(
        IServicioCache cache,
        IMapper mapper,
        ILogger<ObtenerGruposProductoCasoDeUso> logger)
    {
        _cache = cache;
        _mapper = mapper;
        _logger = logger;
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
                _logger.LogError("Formato inválido de planes en Redis para Sponsor {idSponsor}", request.idSponsor);
                return new ObtenerGruposProductoResultado(
                    Exitoso: false,
                    MensajeError: "Error al procesar datos de planes",
                    Errores: new List<string> { "Formato de datos inválido en caché" }
                );
            }

            // 4. Extraer grupos de productos (con filtro opcional por tipoCliente)
            var grupos = ExtraerGruposDeProductos(planesArray, validacionSponsor.nombreSponsor, request.tipoCliente);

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
            _logger.LogError(ex, 
                "Error al obtener grupos de productos para Sponsor {idSponsor}",
                request.idSponsor);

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
            // Obtener catálogo de empresas/sponsors desde caché
            var claveEmpresas = "affinity:catalogos:empresas";
            var jsonEmpresas = await _cache.ObtenerRawAsync(claveEmpresas, cancellationToken);

            if (string.IsNullOrEmpty(jsonEmpresas))
            {
                _logger.LogWarning("Catálogo de empresas no disponible en caché");
                return (false, "Sistema temporalmente no disponible. Intente nuevamente.", null);
            }

            var empresasArray = JsonSerializer.Deserialize<JsonElement>(jsonEmpresas);

            // Buscar el sponsor específico
            foreach (var empresa in empresasArray.EnumerateArray())
            {
                if (empresa.TryGetProperty("id", out var companyId))
                {
                    var id = ObtenerValorLong(companyId);
                    
                    if (id.HasValue && id.Value == sponsorId)
                    {
                        // Verificar que esté activo
                        if (empresa.TryGetProperty("status", out var status))
                        {
                            var estadoStr = status.GetString();
                            if (estadoStr != null && !estadoStr.Equals(Constantes.Affinity.StatusActivo, StringComparison.OrdinalIgnoreCase))
                            {
                                return (false, $"El sponsor {sponsorId} no está activo", null);
                            }
                        }

                        // Verificar que sea sponsor
                        if (empresa.TryGetProperty("classification_id", out var classification))
                        {
                            var classId = ObtenerValorLong(classification);
                            if (!classId.HasValue || classId.Value != Constantes.Affinity.ClassificationIdSponsor)
                            {
                                return (false, $"La empresa {sponsorId} no es un sponsor válido", null);
                            }
                        }

                        // Obtener nombre del sponsor
                        string? nombreSponsor = null;
                        if (empresa.TryGetProperty("name", out var nombre))
                        {
                            nombreSponsor = nombre.GetString();
                        }

                        return (true, "Sponsor válido", nombreSponsor);
                    }
                }
            }

            return (false, $"El sponsor {sponsorId} no existe en el sistema", null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al validar sponsor {SponsorId}", sponsorId);
            return (false, "Error al validar sponsor", null);
        }
    }

    /// <summary>
    /// Extrae y agrupa los productos desde los planes
    /// </summary>
    /// <param name="planesArray">Array de planes desde el caché</param>
    /// <param name="nombreSponsor">Nombre del sponsor</param>
    /// <param name="tipoCliente">Filtro opcional: NATURAL, JURIDICO o null para todos</param>
    private List<GrupoProductoDto> ExtraerGruposDeProductos(
        JsonElement planesArray,
        string? nombreSponsor,
        string? tipoCliente = null)
    {
        var gruposDict = new Dictionary<long, GrupoProductoDto>();

        foreach (var plan in planesArray.EnumerateArray())
        {
            try
            {
                // Validar que el plan esté activo
                if (!EsPlanActivo(plan))
                {
                    continue;
                }

                // Extraer información del grupo de producto usando AutoMapper
                GrupoProductoDto? grupo = null;
                try
                {
                    grupo = _mapper.Map<GrupoProductoDto>(plan);
                }
                catch (AutoMapper.AutoMapperMappingException)
                {
                    continue;
                }
                
                if (grupo == null)
                {
                    continue;
                }

                // Filtrar por tipoCliente si se especificó
                if (!string.IsNullOrWhiteSpace(tipoCliente))
                {
                    // Si el grupo no tiene tipoCliente definido o no coincide con el filtro, omitirlo
                    if (string.IsNullOrWhiteSpace(grupo.TipoCliente) ||
                        !grupo.TipoCliente.Equals(tipoCliente, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                }

                // Agregar o actualizar el grupo (agregar productos del mismo grupo)
                if (gruposDict.ContainsKey(grupo.Id))
                {
                    var grupoExistente = gruposDict[grupo.Id];
                    gruposDict[grupo.Id] = grupoExistente with { CantidadProductos = grupoExistente.CantidadProductos + 1 };
                }
                else
                {
                    gruposDict[grupo.Id] = grupo with { CantidadProductos = 1 };
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error al procesar un plan individual");
                // Continuar con los demás planes
                continue;
            }
        }

        // Ordenar grupos por el campo Orden y retornar
        return gruposDict.Values
            .OrderBy(g => g.Orden)
            .ThenBy(g => g.Nombre)
            .ToList();
    }

    /// <summary>
    /// Verifica si un plan está disponible para formularios (activo)
    /// </summary>
    private bool EsPlanActivo(JsonElement plan)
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
    /// Obtiene un valor entero de un JsonElement que puede ser int o double
    /// </summary>
    private long? ObtenerValorLong(JsonElement elemento)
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