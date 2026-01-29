using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Utilities;
using System.Linq;
using System.Text.Json;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener planes con precios organizados jerárquicamente.
/// Flujo:
/// 1. Valida sponsor
/// 2. Obtiene productos por grupos
/// 3. Obtiene planes por productos
/// 4. Obtiene detalle completo con precios
/// 5. Organiza respuesta jerárquicamente por tipo de cobertura y periodicidad
/// </summary>
public class ObtenerPlanesConPreciosCasoDeUso : IObtenerPlanesConPreciosCasoDeUso
{
    private readonly IServicioCache _cache;
    private readonly IServicioAffinityCliente _affinityCliente;
    private readonly ILogger<ObtenerPlanesConPreciosCasoDeUso> _logger;

    private const string PERIODICIDAD_MENSUAL = "MENSUAL";
    private const string PERIODICIDAD_ANUAL = "ANUAL";
    private const string PLAN_PRODUCT_TYPE_NAME = "plan_product_type_name";
    private const string CATALOGO_PLANES = "planes";
    private const string PRODUCT_GROUP_ID = "product_group_id";

    public ObtenerPlanesConPreciosCasoDeUso(
        IServicioCache cache,
        IServicioAffinityCliente affinityCliente,
        ILogger<ObtenerPlanesConPreciosCasoDeUso> logger)
    {
        _cache = cache;
        _affinityCliente = affinityCliente;
        _logger = logger;
    }

    public async Task<ObtenerPlanesConPreciosResultado> EjecutarAsync(
        ObtenerPlanesConPreciosRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            LogInicioConsulta(request);

            var validacionSponsor = await ValidarSponsorAsync(request.IdSponsor, cancellationToken);
            if (!validacionSponsor.esValido)
                return CrearResultadoError(validacionSponsor.mensaje);

            var jsonPlanes = await ObtenerPlanesDesdeCacheAsync(request.IdSponsor, cancellationToken);
            if (string.IsNullOrEmpty(jsonPlanes))
                return CrearResultadoError($"No se encontraron planes disponibles para el sponsor {request.IdSponsor}");

            var resultadoProcesamiento = await ProcesarPlanesYValidar(request, jsonPlanes, validacionSponsor, cancellationToken);
            return resultadoProcesamiento ?? ManejarError(new InvalidOperationException("Error al procesar planes"), request.IdSponsor);
        }
        catch (Exception ex)
        {
            return ManejarError(ex, request.IdSponsor);
        }
    }

    private async Task<ObtenerPlanesConPreciosResultado?> ProcesarPlanesYValidar(
        ObtenerPlanesConPreciosRequest request,
        string jsonPlanes,
        (bool esValido, string mensaje, string? nombreSponsor) validacionSponsor,
        CancellationToken cancellationToken)
    {
        var (idGruposProducto, usarFiltroTipoIdentificacion) = await ProcesarFiltrosYGruposAsync(jsonPlanes, request);
        if (idGruposProducto.Count == 0)
            return CrearResultadoError("Debe proporcionar al menos un grupo de productos o un tipo de identificación para filtrar");

        // Si se usó el fallback (no se encontraron grupos con el filtro), no aplicar el filtro de tipoIdentificacion
        var tipoIdentificacionParaFiltro = usarFiltroTipoIdentificacion ? request.TipoIdentificacion : null;

        var planesAgrupados = ProcesarYAgruparPlanes(
            jsonPlanes,
            idGruposProducto,
            request.Periodicidad,
            tipoIdentificacionParaFiltro);

        if (planesAgrupados.Count == 0)
            return CrearResultadoError("No se encontraron planes que coincidan con los criterios de búsqueda");

        return await ConstruirResultadoExitosoAsync(request, validacionSponsor, planesAgrupados, idGruposProducto, cancellationToken);
    }

    private async Task<ObtenerPlanesConPreciosResultado> ConstruirResultadoExitosoAsync(
        ObtenerPlanesConPreciosRequest request,
        (bool esValido, string mensaje, string? nombreSponsor) validacionSponsor,
        List<PlanAgrupadoDto> planesAgrupados,
        List<long> idGruposProducto,
        CancellationToken cancellationToken)
    {
        var gruposProducto = await ObtenerGruposProductoAsync(
            request.IdSponsor,
            idGruposProducto,
            cancellationToken);

        var periodicidadesDisponibles = ObtenerPeriodicidadesDisponibles(planesAgrupados);

        return CrearResultadoExitoso(request, validacionSponsor, gruposProducto, planesAgrupados, idGruposProducto, periodicidadesDisponibles);
    }

    private ObtenerPlanesConPreciosResultado ManejarError(Exception ex, long sponsorId)
    {
        if (_logger.IsEnabled(LogLevel.Error))
        {
            _logger.LogError(ex,
                "Error al obtener planes con precios para Sponsor {IdSponsor}",
                sponsorId);
        }

        return new ObtenerPlanesConPreciosResultado(
            Exitoso: false,
            MensajeError: "Error interno al procesar la solicitud",
            Errores: new List<string> { ex.Message }
        );
    }

    private void LogInicioConsulta(ObtenerPlanesConPreciosRequest request)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            var grupos = request.IdGruposProducto != null ? string.Join(",", request.IdGruposProducto) : "AUTO";
            var periodicidad = request.Periodicidad ?? "TODAS";
            var tipoIdentificacion = request.TipoIdentificacion?.ToString() ?? "SIN_FILTRO";
            _logger.LogInformation(
                "Iniciando obtención de planes con precios. Sponsor: {IdSponsor}, Grupos: {Grupos}, Periodicidad: {Periodicidad}, TipoIdentificacion: {TipoIdentificacion}",
                request.IdSponsor, grupos, periodicidad, tipoIdentificacion);
        }
    }

    private async Task<string?> ObtenerPlanesDesdeCacheAsync(long sponsorId, CancellationToken cancellationToken)
    {
        var clavePlanes = $"affinity:catalogos:planes:sponsor_id={sponsorId}";
        
        LogBusquedaEnCache(clavePlanes);
        
        var jsonPlanes = await _cache.ObtenerRawAsync(clavePlanes, cancellationToken);
        
        if (EsArrayVacioEnRedis(jsonPlanes, sponsorId))
            return null;

        if (!string.IsNullOrEmpty(jsonPlanes))
        {
            LogPlanesObtenidosDelCache(jsonPlanes);
            return jsonPlanes;
        }

        return await ObtenerPlanesDesdeAffinityAsync(sponsorId, clavePlanes, cancellationToken);
    }

    private void LogBusquedaEnCache(string clavePlanes)
    {
        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Buscando planes en caché con clave: {ClavePlanes}", clavePlanes);
        }
    }

    private bool EsArrayVacioEnRedis(string? jsonPlanes, long sponsorId)
    {
        if (string.IsNullOrEmpty(jsonPlanes))
            return false;

        var esArrayVacio = jsonPlanes.Trim() == "[]" || jsonPlanes.Trim() == "null";
        if (esArrayVacio && _logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning("Redis contiene array vacío para planes del sponsor {IdSponsor}. Retornando null sin consultar Affinity", sponsorId);
        }
        return esArrayVacio;
    }

    private void LogPlanesObtenidosDelCache(string jsonPlanes)
    {
        if (_logger.IsEnabled(LogLevel.Debug))
        {
            var preview = jsonPlanes.Length > 200 ? string.Concat(jsonPlanes.AsSpan(0, 200), "...") : jsonPlanes;
            _logger.LogDebug("Planes obtenidos del caché (preview): {Preview}", preview);
        }
    }

    private async Task<string?> ObtenerPlanesDesdeAffinityAsync(long sponsorId, string clavePlanes, CancellationToken cancellationToken)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Planes no disponibles en caché para Sponsor {IdSponsor}. Obteniendo desde Affinity", sponsorId);
        }

        try
        {
            var parametrosParaAffinity = new Dictionary<string, string>
            {
                { "sponsor_id", sponsorId.ToString() }
            };

            var jsonPlanes = await _affinityCliente.ObtenerCatalogoAsync(CATALOGO_PLANES, parametrosParaAffinity, cancellationToken);
            
            if (!string.IsNullOrEmpty(jsonPlanes))
            {
                await GuardarPlanesEnCacheAsync(clavePlanes, jsonPlanes, sponsorId, cancellationToken);
                return jsonPlanes;
            }
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener planes desde Affinity para Sponsor {IdSponsor}", sponsorId);
            }
        }

        if (_logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning("No se pudieron obtener planes desde Affinity para Sponsor {IdSponsor}", sponsorId);
        }

        return null;
    }

    private async Task GuardarPlanesEnCacheAsync(string clavePlanes, string jsonPlanes, long sponsorId, CancellationToken cancellationToken)
    {
        var ttl = TimeSpan.FromMinutes(30);
        await _cache.GuardarAsync(clavePlanes, jsonPlanes, ttl, cancellationToken);
        
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Planes obtenidos desde Affinity y guardados en caché para Sponsor {IdSponsor}", sponsorId);
        }
    }

    private async Task<(List<long> grupos, bool usarFiltroTipoIdentificacion)> ProcesarFiltrosYGruposAsync(string jsonPlanes, ObtenerPlanesConPreciosRequest request)
    {
        var jsonElement = JsonSerializer.Deserialize<JsonElement>(jsonPlanes);
        var planesArray = ExtraerArrayDeJson(jsonElement, CATALOGO_PLANES);
        
        if (planesArray.ValueKind != JsonValueKind.Array)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError("El JSON de planes no contiene un array válido. ValueKind: {ValueKind}", planesArray.ValueKind);
            }
            return (new List<long>(), false);
        }
        
        var idGruposProducto = request.IdGruposProducto ?? new List<long>();

        if (request.TipoIdentificacion.HasValue)
        {
            var gruposExtraidos = ExtraerGruposDePlanesFiltrados(planesArray, request.TipoIdentificacion.Value);
            if (gruposExtraidos.Count == 0)
            {
                // Si no se encuentran grupos con el filtro de tipo de identificación,
                // intentar obtener todos los grupos disponibles (sin filtro)
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning(
                        "No se encontraron grupos de productos para el tipo de identificación {TipoIdentificacion}. Se intentará obtener todos los grupos disponibles sin filtrar por tipo de identificación.",
                        request.TipoIdentificacion.Value);
                }
                
                var todosLosGrupos = ExtraerTodosLosGruposDisponibles(planesArray);
                if (todosLosGrupos.Count > 0)
                {
                    // Devolver los grupos y false para indicar que NO se debe usar el filtro de tipoIdentificacion
                    return (todosLosGrupos, false);
                }
                
                // Si aún así no hay grupos, devolver lista vacía
                return (new List<long>(), true);
            }

            if (idGruposProducto.Count == 0)
            {
                idGruposProducto = gruposExtraidos;
            }
            
            // Se encontraron grupos con el filtro, usar el filtro al procesar planes
            return (idGruposProducto, true);
        }
        else if (idGruposProducto.Count == 0)
        {
            // Si no se proporciona tipo de identificación ni grupos, obtener todos los grupos disponibles
            idGruposProducto = ExtraerTodosLosGruposDisponibles(planesArray);
            return (idGruposProducto, false);
        }

        // Se proporcionaron grupos explícitamente, no usar filtro de tipoIdentificacion
        return (idGruposProducto, false);
    }

    private static ObtenerPlanesConPreciosResultado CrearResultadoError(string mensaje)
    {
        return new ObtenerPlanesConPreciosResultado(
            Exitoso: false,
            MensajeError: mensaje
        );
    }

    private ObtenerPlanesConPreciosResultado CrearResultadoExitoso(
        ObtenerPlanesConPreciosRequest request,
        (bool esValido, string mensaje, string? nombreSponsor) validacionSponsor,
        List<GrupoProductoConPlanesDto> gruposProducto,
        List<PlanAgrupadoDto> planesAgrupados,
        List<long> idGruposProducto,
        List<string> periodicidadesDisponibles)
    {
        var respuesta = CrearRespuestaExitoso(request, validacionSponsor, gruposProducto, planesAgrupados, idGruposProducto, periodicidadesDisponibles);
        LogResultadoExitoso(gruposProducto, planesAgrupados);
        return new ObtenerPlanesConPreciosResultado(Exitoso: true, Data: respuesta);
    }

    private static ObtenerPlanesConPreciosResponse CrearRespuestaExitoso(
        ObtenerPlanesConPreciosRequest request,
        (bool esValido, string mensaje, string? nombreSponsor) validacionSponsor,
        List<GrupoProductoConPlanesDto> gruposProducto,
        List<PlanAgrupadoDto> planesAgrupados,
        List<long> idGruposProducto,
        List<string> periodicidadesDisponibles)
    {
        return new ObtenerPlanesConPreciosResponse(
            IdSponsor: request.IdSponsor,
            NombreSponsor: validacionSponsor.nombreSponsor,
            GruposProducto: gruposProducto,
            PlanesAgrupados: planesAgrupados,
            TotalPlanesUnicos: planesAgrupados.Count,
            PeriodicidadesDisponibles: periodicidadesDisponibles,
            IdGruposConsultados: idGruposProducto,
            TipoIdentificacionFiltrado: request.TipoIdentificacion
        );
    }

    private void LogResultadoExitoso(List<GrupoProductoConPlanesDto> gruposProducto, List<PlanAgrupadoDto> planesAgrupados)
    {
        if (!_logger.IsEnabled(LogLevel.Information))
            return;

        var totalGrupos = gruposProducto.Count;
        var totalPlanes = planesAgrupados.Count;
        _logger.LogInformation(
            "Planes con precios obtenidos exitosamente. Total grupos: {TotalGrupos}, Total planes: {TotalPlanes}",
            totalGrupos, totalPlanes);
    }

    /// <summary>
    /// Extrae los IDs de grupos de productos de los planes que coinciden con el tipo de identificación
    /// </summary>
    private JsonElement ExtraerArrayDeJson(JsonElement jsonElement, string nombreCatalogo)
    {
        if (jsonElement.ValueKind == JsonValueKind.Array)
        {
            // Caso 1: Array directo
            return jsonElement;
        }
        
        if (jsonElement.ValueKind == JsonValueKind.Object)
        {
            // Caso 2: Objeto con propiedad "datos" (camelCase español)
            if (jsonElement.TryGetProperty("datos", out var datosProperty) && datosProperty.ValueKind == JsonValueKind.Array)
            {
                return datosProperty;
            }
            // Caso 3: Objeto con propiedad "data" (camelCase inglés)
            if (jsonElement.TryGetProperty("data", out var dataProperty) && dataProperty.ValueKind == JsonValueKind.Array)
            {
                return dataProperty;
            }
            
            // Log para diagnóstico
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                var propiedades = jsonElement.EnumerateObject().Select(p => $"{p.Name} ({p.Value.ValueKind})").ToList();
                _logger.LogWarning(
                    "El JSON de {Catalogo} tiene un formato inesperado. ValueKind: {ValueKind}, Propiedades disponibles: {Propiedades}",
                    nombreCatalogo, jsonElement.ValueKind, string.Join(", ", propiedades));
            }
        }
        
        // Si no se puede extraer un array, retornar el elemento original
        // Esto causará un error más adelante, pero al menos tendremos información de diagnóstico
        return jsonElement;
    }

    private List<long> ExtraerGruposDePlanesFiltrados(JsonElement planesArray, int tipoIdentificacion)
    {
        var grupos = new HashSet<long>();
        var tipoIdentificacionStr = tipoIdentificacion.ToString();

        foreach (var plan in planesArray.EnumerateArray())
        {
            try
            {
                if (!EsPlanValidoParaExtraccion(plan, tipoIdentificacionStr, out var grupoId))
                    continue;

                if (grupoId.HasValue)
                {
                    grupos.Add(grupoId.Value);
                }
            }
            catch (Exception ex)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                    _logger.LogWarning(ex, "Error al procesar plan para extracción de grupos");
            }
        }

        return grupos.ToList();
    }

    private static bool EsPlanValidoParaExtraccion(JsonElement plan, string tipoIdentificacionStr, out long? grupoId)
    {
        grupoId = null;

        if (!EsPlanActivo(plan))
            return false;

        if (!CumpleFiltroTipoIdentificacion(plan, tipoIdentificacionStr))
            return false;

        if (!plan.TryGetProperty(PRODUCT_GROUP_ID, out var groupIdProp))
            return false;

        grupoId = ObtenerValorLong(groupIdProp);
        return grupoId.HasValue;
    }

    /// <summary>
    /// Extrae todos los IDs de grupos de productos disponibles sin filtrar por tipo de identificación
    /// </summary>
    private static List<long> ExtraerTodosLosGruposDisponibles(JsonElement planesArray)
    {
        var grupos = new HashSet<long>();

        foreach (var plan in planesArray.EnumerateArray())
        {
            try
            {
                if (!EsPlanActivo(plan))
                    continue;

                if (!plan.TryGetProperty(PRODUCT_GROUP_ID, out var groupIdProp))
                    continue;

                var grupoId = ObtenerValorLong(groupIdProp);
                if (grupoId.HasValue)
                {
                    grupos.Add(grupoId.Value);
                }
            }
            catch
            {
                // Ignorar errores al procesar planes individuales
            }
        }

        return grupos.ToList();
    }

    /// <summary>
    /// Obtiene la información completa de los grupos de productos desde el caché de grupos-producto
    /// </summary>
    private async Task<List<GrupoProductoConPlanesDto>> ObtenerGruposProductoAsync(
        long sponsorId,
        List<long> idGrupos,
        CancellationToken cancellationToken)
    {
        try
        {
            var grupos = await ObtenerGruposDesdeCacheAsync(sponsorId, idGrupos, cancellationToken);
            if (grupos.Count > 0)
                return OrdenarGrupos(grupos);

            grupos = await ObtenerGruposDesdePlanesAsync(sponsorId, idGrupos, cancellationToken);
            return OrdenarGrupos(grupos);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
                _logger.LogWarning(ex, "Error al obtener grupos de productos, se continuará sin información completa de grupos");
            return new List<GrupoProductoConPlanesDto>();
        }
    }

    private static List<GrupoProductoConPlanesDto> OrdenarGrupos(List<GrupoProductoConPlanesDto> grupos)
    {
        return grupos.OrderBy(g => g.Orden).ThenBy(g => g.Nombre).ToList();
    }

    private async Task<List<GrupoProductoConPlanesDto>> ObtenerGruposDesdeCacheAsync(
        long sponsorId,
        List<long> idGrupos,
        CancellationToken cancellationToken)
    {
        var claveGrupos = $"affinity:catalogos:grupos-producto:sponsor_id={sponsorId}";
        var jsonGrupos = await _cache.ObtenerRawAsync(claveGrupos, cancellationToken);

        if (string.IsNullOrEmpty(jsonGrupos))
            return new List<GrupoProductoConPlanesDto>();

        var gruposData = JsonSerializer.Deserialize<JsonElement>(jsonGrupos);
        
        if (gruposData.TryGetProperty("grupos", out var gruposArray))
        {
            return ExtraerGruposDesdeJson(gruposArray, idGrupos);
        }
        
        if (gruposData.ValueKind == JsonValueKind.Array)
        {
            return ExtraerGruposDesdeJson(gruposData, idGrupos);
        }

        return new List<GrupoProductoConPlanesDto>();
    }

    private async Task<List<GrupoProductoConPlanesDto>> ObtenerGruposDesdePlanesAsync(
        long sponsorId,
        List<long> idGrupos,
        CancellationToken cancellationToken)
    {
        var clavePlanes = $"affinity:catalogos:planes:sponsor_id={sponsorId}";
        var jsonPlanes = await _cache.ObtenerRawAsync(clavePlanes, cancellationToken);

        if (string.IsNullOrEmpty(jsonPlanes))
            return new List<GrupoProductoConPlanesDto>();

        var jsonElement = JsonSerializer.Deserialize<JsonElement>(jsonPlanes);
        var planesArray = ExtraerArrayDeJson(jsonElement, CATALOGO_PLANES);
        
        if (planesArray.ValueKind != JsonValueKind.Array)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("El JSON de planes no contiene un array válido al extraer grupos. ValueKind: {ValueKind}", planesArray.ValueKind);
            }
            return new List<GrupoProductoConPlanesDto>();
        }
        
        return ExtraerGruposDesdePlanes(planesArray, idGrupos);
    }

    /// <summary>
    /// Extrae grupos de productos desde el JSON de grupos
    /// </summary>
    private List<GrupoProductoConPlanesDto> ExtraerGruposDesdeJson(JsonElement gruposArray, List<long> idGrupos)
    {
        var grupos = new List<GrupoProductoConPlanesDto>();

        foreach (var grupo in gruposArray.EnumerateArray())
        {
            var grupoDto = ProcesarGrupoIndividual(grupo, idGrupos);
            if (grupoDto != null)
                grupos.Add(grupoDto);
        }

        return grupos;
    }

    private GrupoProductoConPlanesDto? ProcesarGrupoIndividual(JsonElement grupo, List<long> idGrupos)
    {
        try
        {
            if (!ValidarYExtraerIdGrupo(grupo, idGrupos, out var id))
                return null;

            var metadata = ExtraerMetadataGrupo(grupo);
            return CrearGrupoProductoDto(grupo, id!.Value, metadata);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
                _logger.LogWarning(ex, "Error al procesar grupo de productos");
            return null;
        }
    }

    private static bool ValidarYExtraerIdGrupo(JsonElement grupo, List<long> idGrupos, out long? id)
    {
        id = null;

        if (!grupo.TryGetProperty("id", out var idProp))
            return false;

        id = ObtenerValorLong(idProp);
        return id.HasValue && idGrupos.Contains(id.Value);
    }

    private static GrupoProductoMetadataDto? ExtraerMetadataGrupo(JsonElement grupo)
    {
        if (!grupo.TryGetProperty("metadata", out var metadataProp) || metadataProp.ValueKind != JsonValueKind.Object)
            return null;

        string? tipoProducto = null;
        bool? requiereDigitalizacion = null;

        if (metadataProp.TryGetProperty("tipoProducto", out var tipoProp))
            tipoProducto = tipoProp.GetString();

        if (metadataProp.TryGetProperty("requiereDigitalizacion", out var digitProp))
            requiereDigitalizacion = digitProp.ValueKind == JsonValueKind.True;

        return new GrupoProductoMetadataDto(tipoProducto, requiereDigitalizacion);
    }

    private static GrupoProductoConPlanesDto CrearGrupoProductoDto(JsonElement grupo, long id, GrupoProductoMetadataDto? metadata)
    {
        return new GrupoProductoConPlanesDto(
            Id: id,
            Codigo: ObtenerPropiedad(grupo, "codigo"),
            Nombre: ObtenerPropiedad(grupo, "nombre") ?? "",
            Descripcion: ObtenerPropiedad(grupo, "descripcion"),
            Orden: (int)(ObtenerValorLong(grupo, "orden") ?? 0),
            Activo: grupo.TryGetProperty("activo", out var activoProp) && activoProp.ValueKind == JsonValueKind.True,
            TipoCliente: ObtenerPropiedad(grupo, "tipoCliente"),
            CantidadProductos: (int)(ObtenerValorLong(grupo, "cantidadProductos") ?? 0),
            Metadata: metadata
        );
    }

    /// <summary>
    /// Extrae información de grupos desde los planes (fallback si no hay caché de grupos)
    /// </summary>
    private List<GrupoProductoConPlanesDto> ExtraerGruposDesdePlanes(JsonElement planesArray, List<long> idGrupos)
    {
        var gruposDict = new Dictionary<long, GrupoProductoConPlanesDto>();

        foreach (var plan in planesArray.EnumerateArray())
        {
            try
            {
                if (!ValidarPlanParaExtraccionGrupo(plan, idGrupos, out var grupoId))
                    continue;

                if (gruposDict.TryGetValue(grupoId!.Value, out var existing))
                {
                    gruposDict[grupoId.Value] = existing with { CantidadProductos = existing.CantidadProductos + 1 };
                    continue;
                }

                var grupoDto = CrearGrupoDesdePlan(plan, grupoId.Value);
                gruposDict[grupoId.Value] = grupoDto;
            }
            catch (Exception ex)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                    _logger.LogWarning(ex, "Error al extraer grupo desde plan");
            }
        }

        return gruposDict.Values.ToList();
    }

    private static bool ValidarPlanParaExtraccionGrupo(JsonElement plan, List<long> idGrupos, out long? grupoId)
    {
        grupoId = null;

        if (!EsPlanActivo(plan))
            return false;

        if (!plan.TryGetProperty(PRODUCT_GROUP_ID, out var groupIdProp))
            return false;

        grupoId = ObtenerValorLong(groupIdProp);
        return grupoId.HasValue && idGrupos.Contains(grupoId.Value);
    }

    private static GrupoProductoConPlanesDto CrearGrupoDesdePlan(JsonElement plan, long grupoId)
    {
        var metadata = ExtraerMetadataDesdePlan(plan);
        var tipoCliente = DeterminarTipoClienteDesdePlan(plan);

        return new GrupoProductoConPlanesDto(
            Id: grupoId,
            Codigo: ObtenerPropiedad(plan, "product_code"),
            Nombre: ObtenerPropiedad(plan, "product_group_name") ?? "",
            Descripcion: null,
            Orden: (int)grupoId,
            Activo: true,
            TipoCliente: tipoCliente,
            CantidadProductos: 1,
            Metadata: metadata
        );
    }

    private static GrupoProductoMetadataDto ExtraerMetadataDesdePlan(JsonElement plan)
    {
        string? tipoProducto = ObtenerPropiedad(plan, PLAN_PRODUCT_TYPE_NAME);
        bool? requiereDigitalizacion = null;
        
        if (plan.TryGetProperty("is_digitalization_required", out var digitProp))
            requiereDigitalizacion = digitProp.ValueKind == JsonValueKind.True;

        return new GrupoProductoMetadataDto(tipoProducto, requiereDigitalizacion);
    }

    private static string DeterminarTipoClienteDesdePlan(JsonElement plan)
    {
        var tipoProducto = ObtenerPropiedad(plan, PLAN_PRODUCT_TYPE_NAME);
        return tipoProducto?.Equals("PERSONA", StringComparison.OrdinalIgnoreCase) == true
            ? "NATURAL"
            : "JURIDICO";
    }

    private List<PlanAgrupadoDto> ProcesarYAgruparPlanes(
        string jsonPlanes,
        List<long> idGruposProducto,
        string? periodicidadFiltro,
        int? tipoIdentificacion = null)
    {
        try
        {
            var jsonElement = JsonSerializer.Deserialize<JsonElement>(jsonPlanes);
            var planesArray = ExtraerArrayDeJson(jsonElement, CATALOGO_PLANES);
            
            if (planesArray.ValueKind != JsonValueKind.Array)
            {
                if (_logger.IsEnabled(LogLevel.Error))
                {
                    _logger.LogError("El JSON de planes no contiene un array válido. ValueKind: {ValueKind}", planesArray.ValueKind);
                }
                return new List<PlanAgrupadoDto>();
            }
            
            var tipoIdentificacionStr = tipoIdentificacion?.ToString();
            var planesAgrupados = ProcesarPlanesArray(planesArray, idGruposProducto, periodicidadFiltro, tipoIdentificacionStr);
            return ConstruirYOrdenarPlanes(planesAgrupados);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
                _logger.LogError(ex, "Error al procesar y agrupar planes");
            return new List<PlanAgrupadoDto>();
        }
    }

    private Dictionary<string, PlanAgrupadoBuilder> ProcesarPlanesArray(
        JsonElement planesArray,
        List<long> idGruposProducto,
        string? periodicidadFiltro,
        string? tipoIdentificacionStr)
    {
        var planesAgrupados = new Dictionary<string, PlanAgrupadoBuilder>();

        foreach (var plan in planesArray.EnumerateArray())
        {
            try
            {
                ProcesarPlanIndividual(plan, planesAgrupados, idGruposProducto, periodicidadFiltro, tipoIdentificacionStr);
            }
            catch (Exception ex)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                    _logger.LogWarning(ex, "Error al procesar un plan individual");
            }
        }

        return planesAgrupados;
    }

    private static List<PlanAgrupadoDto> ConstruirYOrdenarPlanes(Dictionary<string, PlanAgrupadoBuilder> planesAgrupados)
    {
        return planesAgrupados.Values
            .Select(b => b.Construir())
            .OrderBy(p => p.GrupoProductoId)
            .ThenBy(p => p.ProductoId)
            .ThenBy(p => p.NombrePlan)
            .ToList();
    }

    private static void ProcesarPlanIndividual(
        JsonElement plan,
        Dictionary<string, PlanAgrupadoBuilder> planesAgrupados,
        List<long> idGruposProducto,
        string? periodicidadFiltro,
        string? tipoIdentificacionStr)
    {
        if (!ValidarPlanBasico(plan, tipoIdentificacionStr))
            return;

        if (!ValidarGrupoProducto(plan, idGruposProducto, out var grupoId))
            return;

        if (!ValidarPeriodicidad(plan, periodicidadFiltro, out var periodicidad))
            return;

        var planInfo = ExtraerInformacionPlan(plan);
        if (planInfo == null)
            return;

        var tipoCobertura = DeterminarTipoCobertura(plan);
        var builder = ObtenerOCrearBuilder(plan, planesAgrupados, planInfo, grupoId!.Value);
        
        if (periodicidad != null)
        {
            var detallePrecio = CrearDetallePrecio(planInfo, periodicidad);
            builder.AgregarPrecio(tipoCobertura, periodicidad, detallePrecio);
        }
    }

    private static bool ValidarPlanBasico(JsonElement plan, string? tipoIdentificacionStr)
    {
        if (!EsPlanActivo(plan))
            return false;

        if (!string.IsNullOrEmpty(tipoIdentificacionStr) && !CumpleFiltroTipoIdentificacion(plan, tipoIdentificacionStr))
            return false;

        return true;
    }

    private static bool ValidarGrupoProducto(JsonElement plan, List<long> idGruposProducto, out long? grupoId)
    {
        grupoId = null;
        
        if (!plan.TryGetProperty(PRODUCT_GROUP_ID, out var groupIdProp))
            return false;

        grupoId = ObtenerValorLong(groupIdProp);
        if (!grupoId.HasValue || !idGruposProducto.Contains(grupoId.Value))
            return false;

        return true;
    }

    private static bool ValidarPeriodicidad(JsonElement plan, string? periodicidadFiltro, out string? periodicidad)
    {
        periodicidad = ObtenerPropiedad(plan, "periodicity_name")?.ToUpperInvariant();
        
        if (string.IsNullOrEmpty(periodicidad))
            return false;

        if (!string.IsNullOrEmpty(periodicidadFiltro) && 
            !periodicidad.Equals(periodicidadFiltro, StringComparison.OrdinalIgnoreCase))
            return false;

        return true;
    }

    private static PlanAgrupadoBuilder ObtenerOCrearBuilder(
        JsonElement plan,
        Dictionary<string, PlanAgrupadoBuilder> planesAgrupados,
        PlanInfoInterno planInfo,
        long grupoId)
    {
        var claveAgrupacion = $"{planInfo.ProductoId}_{planInfo.NombreComercialProducto ?? planInfo.NombreProducto}";

        if (!planesAgrupados.TryGetValue(claveAgrupacion, out var builder))
        {
            builder = new PlanAgrupadoBuilder
            {
                ProductoId = planInfo.ProductoId,
                NombreProducto = planInfo.NombreProducto,
                NombreComercialProducto = planInfo.NombreComercialProducto,
                CodigoProducto = planInfo.CodigoProducto,
                GrupoProductoId = grupoId,
                NombreGrupoProducto = ObtenerPropiedad(plan, "product_group_name"),
                TipoCliente = planInfo.TipoCliente,
                TipoProducto = planInfo.TipoProducto,
                Coverages = planInfo.Coverages,
                AssistanceServices = planInfo.AssistanceServices
            };
            planesAgrupados[claveAgrupacion] = builder;
        }

        return builder;
    }

    private static DetallePrecioPlanDto CrearDetallePrecio(PlanInfoInterno planInfo, string periodicidad)
    {
        return new DetallePrecioPlanDto(
            PlanId: planInfo.PlanId,
            NombrePlan: planInfo.NombrePlan ?? "",
            CodigoPlan: planInfo.CodigoPlan,
            Precio: planInfo.Precio,
            PeriodicidadId: planInfo.PeriodicidadId,
            PeriodicidadNombre: periodicidad,
            Disponible: true,
            EdadMinimaIngreso: planInfo.EdadMinimaIngreso,
            EdadMaximaIngreso: planInfo.EdadMaximaIngreso,
            EdadMaximaPermanencia: planInfo.EdadMaximaPermanencia
        );
    }

    private static bool CumpleFiltroTipoIdentificacion(JsonElement plan, string tipoIdentificacionStr)
    {
        if (!plan.TryGetProperty("allowed_identification_types", out var allowedTypesProp))
            return false;

        var allowedTypes = allowedTypesProp.GetString();
        if (string.IsNullOrEmpty(allowedTypes))
            return false;

        var tiposPermitidos = allowedTypes.Split(',').Select(t => t.Trim()).ToList();
        return tiposPermitidos.Contains(tipoIdentificacionStr);
    }

    private static PlanInfoInterno? ExtraerInformacionPlan(JsonElement plan)
    {
        var ids = ValidarYExtraerIds(plan);
        if (ids == null)
            return null;

        return CrearPlanInfoInterno(plan, ids.Value);
    }

    private static PlanInfoInterno CrearPlanInfoInterno(JsonElement plan, (long PlanId, long ProductoId) ids)
    {
        var propiedadesBasicas = ExtraerPropiedadesBasicas(plan);
        var propiedadesEdad = ExtraerPropiedadesEdad(plan);
        var servicios = ExtraerServicios(plan);

        return new PlanInfoInterno
        {
            PlanId = ids.PlanId,
            ProductoId = ids.ProductoId,
            NombrePlan = propiedadesBasicas.NombrePlan,
            CodigoPlan = propiedadesBasicas.CodigoPlan,
            NombreProducto = propiedadesBasicas.NombreProducto,
            NombreComercialProducto = propiedadesBasicas.NombreComercialProducto,
            CodigoProducto = propiedadesBasicas.CodigoProducto,
            Precio = propiedadesBasicas.Precio,
            PeriodicidadId = propiedadesBasicas.PeriodicidadId,
            TipoCliente = propiedadesBasicas.TipoCliente,
            TipoProducto = propiedadesBasicas.TipoProducto,
            EdadMinimaIngreso = propiedadesEdad.EdadMinimaIngreso,
            EdadMaximaIngreso = propiedadesEdad.EdadMaximaIngreso,
            EdadMaximaPermanencia = propiedadesEdad.EdadMaximaPermanencia,
            Coverages = servicios.Coverages,
            AssistanceServices = servicios.AssistanceServices
        };
    }

    private static (string? NombrePlan, string? CodigoPlan, string? NombreProducto, string? NombreComercialProducto, string? CodigoProducto, decimal Precio, int PeriodicidadId, string? TipoCliente, string? TipoProducto) ExtraerPropiedadesBasicas(JsonElement plan)
    {
        return (
            NombrePlan: ObtenerPropiedad(plan, "plan_name"),
            CodigoPlan: ObtenerPropiedad(plan, "plan_code"),
            NombreProducto: ObtenerPropiedad(plan, "product_name"),
            NombreComercialProducto: ObtenerPropiedad(plan, "comercial_product_name"),
            CodigoProducto: ObtenerPropiedad(plan, "product_code"),
            Precio: ObtenerDecimal(plan, "price") ?? 0,
            PeriodicidadId: (int)(ObtenerValorLong(plan, "periodicity_id") ?? 0),
            TipoCliente: DeterminarTipoCliente(plan),
            TipoProducto: ObtenerPropiedad(plan, PLAN_PRODUCT_TYPE_NAME)
        );
    }

    private static (int? EdadMinimaIngreso, int? EdadMaximaIngreso, int? EdadMaximaPermanencia) ExtraerPropiedadesEdad(JsonElement plan)
    {
        return (
            EdadMinimaIngreso: (int?)(ObtenerValorLong(plan, "minimum_entry_age")),
            EdadMaximaIngreso: (int?)(ObtenerValorLong(plan, "maximum_entry_age")),
            EdadMaximaPermanencia: (int?)(ObtenerValorLong(plan, "maximum_permanence_age"))
        );
    }

    private static (string? Coverages, string? AssistanceServices) ExtraerServicios(JsonElement plan)
    {
        return (
            Coverages: ExtraerCoverages(plan),
            AssistanceServices: ExtraerAssistanceServices(plan)
        );
    }

    private static (long PlanId, long ProductoId)? ValidarYExtraerIds(JsonElement plan)
    {
        if (!plan.TryGetProperty("plan_id", out var planIdProp))
            return null;

        var planId = ObtenerValorLong(planIdProp);
        if (!planId.HasValue || planId.Value <= 0)
            return null;

        if (!plan.TryGetProperty("product_id", out var productIdProp))
            return null;

        var productId = ObtenerValorLong(productIdProp);
        if (!productId.HasValue || productId.Value <= 0)
            return null;

        return (planId.Value, productId.Value);
    }

    private static string? ExtraerCoverages(JsonElement plan)
    {
        if (!plan.TryGetProperty("coverages", out var coveragesProp))
            return null;

        if (coveragesProp.ValueKind == JsonValueKind.String)
            return coveragesProp.GetString();

        if (coveragesProp.ValueKind != JsonValueKind.Null && coveragesProp.ValueKind != JsonValueKind.Undefined)
            return coveragesProp.GetRawText();

        return null;
    }

    private static string? ExtraerAssistanceServices(JsonElement plan)
    {
        if (!plan.TryGetProperty("assistance_services", out var assistanceProp))
            return null;

        if (assistanceProp.ValueKind == JsonValueKind.String)
            return assistanceProp.GetString();

        if (assistanceProp.ValueKind != JsonValueKind.Null && assistanceProp.ValueKind != JsonValueKind.Undefined)
            return assistanceProp.GetRawText();

        return null;
    }

    private static TipoCobertura DeterminarTipoCobertura(JsonElement plan)
    {
        var contenido = false;
        var estructura = false;

        // Nota: La API tiene un espacio extra en "is_content_covered "
        if (plan.TryGetProperty("is_content_covered ", out var contentProp))
        {
            contenido = contentProp.ValueKind == JsonValueKind.True;
        }
        else if (plan.TryGetProperty("is_content_covered", out var contentProp2))
        {
            contenido = contentProp2.ValueKind == JsonValueKind.True;
        }

        if (plan.TryGetProperty("is_structure_covered", out var structureProp))
        {
            estructura = structureProp.ValueKind == JsonValueKind.True;
        }

        if (contenido && estructura)
            return TipoCobertura.ContenidoEstructura;
        if (contenido)
            return TipoCobertura.Contenido;
        if (estructura)
            return TipoCobertura.Estructura;

        // Si no tiene cobertura específica, tratarlo como contenido por defecto
        return TipoCobertura.Contenido;
    }

    private static string? DeterminarTipoCliente(JsonElement plan)
    {
        var tipoProducto = ObtenerPropiedad(plan, PLAN_PRODUCT_TYPE_NAME);
        if (string.IsNullOrEmpty(tipoProducto))
            return null;

        // PERSONA = NATURAL, BIENES = JURIDICO
        return tipoProducto.Equals("PERSONA", StringComparison.OrdinalIgnoreCase) 
            ? "NATURAL" 
            : "JURIDICO";
    }

    private static List<string> ObtenerPeriodicidadesDisponibles(List<PlanAgrupadoDto> planesAgrupados)
    {
        var periodicidades = new HashSet<string>();

        foreach (var plan in planesAgrupados)
        {
            if (TienePeriodicidadMensual(plan))
            {
                periodicidades.Add(PERIODICIDAD_MENSUAL);
            }

            if (TienePeriodicidadAnual(plan))
            {
                periodicidades.Add(PERIODICIDAD_ANUAL);
            }
        }

        return periodicidades.OrderBy(p => p == PERIODICIDAD_MENSUAL ? 0 : 1).ToList();
    }

    private static bool TienePeriodicidadMensual(PlanAgrupadoDto plan)
    {
        return plan.Variantes.Contenido?.Mensual != null ||
               plan.Variantes.Estructura?.Mensual != null ||
               plan.Variantes.ContenidoEstructura?.Mensual != null;
    }

    private static bool TienePeriodicidadAnual(PlanAgrupadoDto plan)
    {
        return plan.Variantes.Contenido?.Anual != null ||
               plan.Variantes.Estructura?.Anual != null ||
               plan.Variantes.ContenidoEstructura?.Anual != null;
    }

    private async Task<(bool esValido, string mensaje, string? nombreSponsor)> ValidarSponsorAsync(
        long sponsorId,
        CancellationToken cancellationToken)
    {
        try
        {
            var empresasElement = await ObtenerEmpresasDesdeCacheAsync(cancellationToken);
            if (!empresasElement.HasValue)
            {
                return (false, "Sistema temporalmente no disponible. Intente nuevamente.", null);
            }

            var arrayParaBuscar = ExtraerArrayDeEmpresas(empresasElement.Value);
            if (arrayParaBuscar == null)
            {
                return (false, "Error al procesar catálogo de empresas", null);
            }

            return BuscarYValidarSponsor(arrayParaBuscar.Value, sponsorId);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
                _logger.LogError(ex, "Error al validar sponsor {SponsorId}", sponsorId);
            return (false, "Error al validar sponsor", null);
        }
    }

    private JsonElement? ExtraerArrayDeEmpresas(JsonElement empresasArray)
    {
        if (empresasArray.ValueKind == JsonValueKind.Array)
        {
            return empresasArray;
        }

        if (empresasArray.ValueKind == JsonValueKind.Object)
        {
            return ExtraerArrayDesdeObjeto(empresasArray);
        }

        LogFormatoInesperado(empresasArray.ValueKind);
        return null;
    }

    private JsonElement? ExtraerArrayDesdeObjeto(JsonElement empresasArray)
    {
        if (empresasArray.TryGetProperty("datos", out var datosProperty) && datosProperty.ValueKind == JsonValueKind.Array)
        {
            return datosProperty;
        }

        if (empresasArray.TryGetProperty("data", out var dataProperty) && dataProperty.ValueKind == JsonValueKind.Array)
        {
            return dataProperty;
        }

        LogFormatoInesperadoConPropiedades(empresasArray);
        return null;
    }

    private void LogFormatoInesperado(JsonValueKind valueKind)
    {
        if (_logger.IsEnabled(LogLevel.Error))
        {
            _logger.LogError("El JSON de empresas tiene un formato inesperado. ValueKind: {ValueKind}", valueKind);
        }
    }

    private void LogFormatoInesperadoConPropiedades(JsonElement empresasArray)
    {
        if (_logger.IsEnabled(LogLevel.Error))
        {
            var propiedades = empresasArray.EnumerateObject().Select(p => $"{p.Name} ({p.Value.ValueKind})").ToList();
            _logger.LogError(
                "El JSON de empresas tiene un formato inesperado. ValueKind: {ValueKind}, Propiedades disponibles: {Propiedades}",
                empresasArray.ValueKind, string.Join(", ", propiedades));
        }
    }

    private async Task<JsonElement?> ObtenerEmpresasDesdeCacheAsync(CancellationToken cancellationToken)
    {
        var claveEmpresas = "affinity:catalogos:empresas";
        var jsonEmpresas = await _cache.ObtenerRawAsync(claveEmpresas, cancellationToken);

        if (string.IsNullOrEmpty(jsonEmpresas))
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("Catálogo de empresas no disponible en caché");
            }
            return null;
        }

        return JsonSerializer.Deserialize<JsonElement>(jsonEmpresas);
    }

    private static (bool esValido, string mensaje, string? nombreSponsor) BuscarYValidarSponsor(
        JsonElement empresasArray,
        long sponsorId)
    {
        foreach (var empresa in empresasArray.EnumerateArray())
        {
            if (!empresa.TryGetProperty("id", out var companyId))
                continue;

            var id = ObtenerValorLong(companyId);
            if (!id.HasValue || id.Value != sponsorId)
                continue;

            return ValidarEmpresaComoSponsor(empresa, sponsorId);
        }

        return (false, $"El sponsor {sponsorId} no existe en el sistema", null);
    }

    private static (bool esValido, string mensaje, string? nombreSponsor) ValidarEmpresaComoSponsor(
        JsonElement empresa,
        long sponsorId)
    {
        if (!ValidarEstadoActivo(empresa, sponsorId, out var mensajeError))
            return (false, mensajeError, null);

        if (!ValidarClassificationId(empresa, sponsorId, out mensajeError))
            return (false, mensajeError, null);

        var nombreSponsor = ObtenerNombreEmpresa(empresa);
        return (true, "Sponsor válido", nombreSponsor);
    }

    private static bool ValidarEstadoActivo(JsonElement empresa, long sponsorId, out string mensajeError)
    {
        mensajeError = string.Empty;

        if (!empresa.TryGetProperty("status", out var status))
            return true;

        var estadoStr = status.GetString();
        if (estadoStr != null && !estadoStr.Equals(Constantes.Affinity.StatusActivo, StringComparison.OrdinalIgnoreCase))
        {
            mensajeError = $"El sponsor {sponsorId} no está activo";
            return false;
        }

        return true;
    }

    private static bool ValidarClassificationId(JsonElement empresa, long sponsorId, out string mensajeError)
    {
        mensajeError = string.Empty;

        if (!empresa.TryGetProperty("classification_id", out var classification))
            return true;

        var classId = ObtenerValorLong(classification);
        if (!classId.HasValue || classId.Value != Constantes.Affinity.ClassificationIdSponsor)
        {
            mensajeError = $"La empresa {sponsorId} no es un sponsor válido";
            return false;
        }

        return true;
    }

    private static string? ObtenerNombreEmpresa(JsonElement empresa)
    {
        if (empresa.TryGetProperty("name", out var nombre))
        {
            return nombre.GetString();
        }
        return null;
    }

    private static bool EsPlanActivo(JsonElement plan)
    {
        if (plan.TryGetProperty("is_available_for_form", out var isAvailable))
        {
            if (isAvailable.ValueKind == JsonValueKind.True)
                return true;
            if (isAvailable.ValueKind == JsonValueKind.False)
                return false;

            var availableStr = isAvailable.GetString();
            return availableStr != null && availableStr.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    private static string? ObtenerPropiedad(JsonElement elemento, string propiedad)
    {
        if (elemento.TryGetProperty(propiedad, out var prop))
        {
            return prop.ValueKind == JsonValueKind.String ? prop.GetString() : null;
        }
        return null;
    }

    private static decimal? ObtenerDecimal(JsonElement elemento, string propiedad)
    {
        if (elemento.TryGetProperty(propiedad, out var prop) &&
            prop.ValueKind == JsonValueKind.Number &&
            prop.TryGetDecimal(out var decimalValue))
        {
            return decimalValue;
        }
        return null;
    }

    private static long? ObtenerValorLong(JsonElement elemento, string propiedad)
    {
        if (elemento.TryGetProperty(propiedad, out var prop))
        {
            return ObtenerValorLong(prop);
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

    // Clases auxiliares internas
    private enum TipoCobertura
    {
        Contenido,
        Estructura,
        ContenidoEstructura
    }

    private sealed class PlanInfoInterno
    {
        public long PlanId { get; set; }
        public long ProductoId { get; set; }
        public string? NombrePlan { get; set; }
        public string? CodigoPlan { get; set; }
        public string? NombreProducto { get; set; }
        public string? NombreComercialProducto { get; set; }
        public string? CodigoProducto { get; set; }
        public decimal Precio { get; set; }
        public int PeriodicidadId { get; set; }
        public string? TipoCliente { get; set; }
        public string? TipoProducto { get; set; }
        public int? EdadMinimaIngreso { get; set; }
        public int? EdadMaximaIngreso { get; set; }
        public int? EdadMaximaPermanencia { get; set; }
        public string? Coverages { get; set; }
        public string? AssistanceServices { get; set; }
    }

    private sealed class PlanAgrupadoBuilder
    {
        public long ProductoId { get; set; }
        public string? NombreProducto { get; set; }
        public string? NombreComercialProducto { get; set; }
        public string? CodigoProducto { get; set; }
        public long GrupoProductoId { get; set; }
        public string? NombreGrupoProducto { get; set; }
        public string? TipoCliente { get; set; }
        public string? TipoProducto { get; set; }
        public string? Coverages { get; set; }
        public string? AssistanceServices { get; set; }

        private DetallePrecioPlanDto? _contenidoMensual;
        private DetallePrecioPlanDto? _contenidoAnual;
        private DetallePrecioPlanDto? _estructuraMensual;
        private DetallePrecioPlanDto? _estructuraAnual;
        private DetallePrecioPlanDto? _contenidoEstructuraMensual;
        private DetallePrecioPlanDto? _contenidoEstructuraAnual;

        public void AgregarPrecio(TipoCobertura tipo, string periodicidad, DetallePrecioPlanDto detalle)
        {
            var esMensual = periodicidad.Equals(PERIODICIDAD_MENSUAL, StringComparison.OrdinalIgnoreCase);

            switch (tipo)
            {
                case TipoCobertura.Contenido:
                    if (esMensual)
                        _contenidoMensual = detalle;
                    else
                        _contenidoAnual = detalle;
                    break;
                case TipoCobertura.Estructura:
                    if (esMensual)
                        _estructuraMensual = detalle;
                    else
                        _estructuraAnual = detalle;
                    break;
                case TipoCobertura.ContenidoEstructura:
                    if (esMensual)
                        _contenidoEstructuraMensual = detalle;
                    else
                        _contenidoEstructuraAnual = detalle;
                    break;
            }
        }

        public PlanAgrupadoDto Construir()
        {
            var variantes = new VariantesPreciosDto(
                Contenido: (_contenidoMensual != null || _contenidoAnual != null)
                    ? new PreciosPorPeriodicidadDto(_contenidoMensual, _contenidoAnual)
                    : null,
                Estructura: (_estructuraMensual != null || _estructuraAnual != null)
                    ? new PreciosPorPeriodicidadDto(_estructuraMensual, _estructuraAnual)
                    : null,
                ContenidoEstructura: (_contenidoEstructuraMensual != null || _contenidoEstructuraAnual != null)
                    ? new PreciosPorPeriodicidadDto(_contenidoEstructuraMensual, _contenidoEstructuraAnual)
                    : null
            );

            return new PlanAgrupadoDto(
                NombrePlan: NombreComercialProducto ?? NombreProducto ?? "",
                ProductoId: ProductoId,
                NombreProducto: NombreProducto,
                NombreComercialProducto: NombreComercialProducto,
                CodigoProducto: CodigoProducto,
                GrupoProductoId: GrupoProductoId,
                NombreGrupoProducto: NombreGrupoProducto,
                TipoCliente: TipoCliente,
                TipoProducto: TipoProducto,
                Variantes: variantes,
                Coverages: Coverages,
                AssistanceServices: AssistanceServices
            );
        }
    }
}
