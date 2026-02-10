using AutoMapper;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Helpers;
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
            var validacionSponsor = await ValidacionSponsorHelper.ValidarSponsorAsync(
                request.idSponsor, _cache, _loggerEventGrid, cancellationToken);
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

            // 4. Extraer grupos de productos (con filtro opcional por tipoCliente y soloActivos)
            var grupos = ExtraerGruposDeProductos(planesArray, request.tipoCliente, (request.SoloActivos ?? true));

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
    /// Extrae y agrupa los productos desde los planes
    /// </summary>
    /// <param name="planesArray">Array de planes desde el caché</param>
    /// <param name="tipoCliente">Filtro opcional: NATURAL, JURIDICO o null para todos</param>
    /// <param name="soloActivos">Si true, solo planes con is_available_for_form; si false, todos</param>
    private List<GrupoProductoDto> ExtraerGruposDeProductos(
        JsonElement planesArray,
        string? tipoCliente = null,
        bool soloActivos = true)
    {
        var gruposDict = new Dictionary<long, GrupoProductoDto>();

        foreach (var plan in planesArray.EnumerateArray())
        {
            try
            {
                var grupo = ProcesarPlanParaGrupo(plan, tipoCliente, soloActivos);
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

    private GrupoProductoDto? ProcesarPlanParaGrupo(JsonElement plan, string? tipoCliente, bool soloActivos)
    {
        if (soloActivos && !ValidacionSponsorHelper.EsPlanActivo(plan))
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
        return ValidacionSponsorHelper.EsPlanActivo(plan);
    }
}