using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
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
    private readonly ILoggerPort _loggerEventGrid;

    private const string PERIODICIDAD_MENSUAL = "MENSUAL";
    private const string PERIODICIDAD_ANUAL = "ANUAL";
    private const string PLAN_PRODUCT_TYPE_NAME = "plan_product_type_name";
    private const string CATALOGO_PLANES = "planes";
    private const string PRODUCT_GROUP_ID = "product_group_id";

    /// <summary>
    /// Inicializa una nueva instancia del caso de uso de planes con precios.
    /// </summary>
    /// <param name="cache">Servicio de caché para catálogos (Affinity).</param>
    /// <param name="affinityCliente">Cliente para obtener datos desde Affinity.</param>
    /// <param name="loggerEventGrid">Logger para registro de eventos y errores.</param>
    public ObtenerPlanesConPreciosCasoDeUso(
        IServicioCache cache,
        IServicioAffinityCliente affinityCliente,
        ILoggerPort loggerEventGrid)
    {
        _cache = cache;
        _affinityCliente = affinityCliente;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la obtención de planes con precios para el sponsor y filtros indicados.
    /// </summary>
    /// <param name="request">Solicitud con IdSponsor, grupos de producto, periodicidad y tipo de identificación.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Resultado con grupos de producto y planes agrupados por cobertura y periodicidad.</returns>
    public async Task<ObtenerPlanesConPreciosResultado> EjecutarAsync(
        ObtenerPlanesConPreciosRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var validacionSponsor = await ValidarSponsorAsync(request.IdSponsor, cancellationToken);
            if (!validacionSponsor.esValido)
                return CrearResultadoError(validacionSponsor.mensaje);

            var jsonPlanes = await ObtenerPlanesDesdeCacheAsync(request.IdSponsor, cancellationToken);
            if (string.IsNullOrEmpty(jsonPlanes))
                return CrearResultadoError($"No se encontraron planes disponibles para el sponsor {request.IdSponsor}");

            var resultadoProcesamiento = await ProcesarPlanesYValidar(request, jsonPlanes, validacionSponsor, cancellationToken);
            return resultadoProcesamiento ?? ManejarError(new InvalidOperationException("Error al procesar planes"));
        }
        catch (Exception ex)
        {
            return ManejarError(ex);
        }
    }

    /// <summary>
    /// Procesa el JSON de planes, aplica filtros de grupos y tipo de identificación, y construye el resultado exitoso o error.
    /// </summary>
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
            tipoIdentificacionParaFiltro,
            (request.SoloActivos ?? true));

        if (planesAgrupados.Count == 0)
            return CrearResultadoError("No se encontraron planes que coincidan con los criterios de búsqueda");

        return await ConstruirResultadoExitosoAsync(request, validacionSponsor, planesAgrupados, idGruposProducto, cancellationToken);
    }

    /// <summary>
    /// Obtiene grupos de producto (caché o desde planes), calcula periodicidades y crea el resultado exitoso.
    /// </summary>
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
            (request.SoloActivos ?? true),
            cancellationToken);

        var periodicidadesDisponibles = ObtenerPeriodicidadesDisponibles(planesAgrupados);

        return CrearResultadoExitoso(request, validacionSponsor, gruposProducto, planesAgrupados, idGruposProducto, periodicidadesDisponibles);
    }

    /// <summary>
    /// Crea un resultado de error a partir de una excepción no controlada.
    /// </summary>
    private static ObtenerPlanesConPreciosResultado ManejarError(Exception ex)
    {
        return new ObtenerPlanesConPreciosResultado(
            Exitoso: false,
            MensajeError: "Error interno al procesar la solicitud",
            Errores: new List<string> { ex.Message }
        );
    }

    /// <summary>
    /// Obtiene el JSON de planes desde caché; si no existe, lo solicita a Affinity y lo guarda en caché.
    /// </summary>
    private async Task<string?> ObtenerPlanesDesdeCacheAsync(long sponsorId, CancellationToken cancellationToken)
    {
        var clavePlanes = $"affinity:catalogos:planes:sponsor_id={sponsorId}";
        
        var jsonPlanes = await _cache.ObtenerRawAsync(clavePlanes, cancellationToken);
        
        if (EsArrayVacioEnRedis(jsonPlanes))
            return null;

        if (!string.IsNullOrEmpty(jsonPlanes))
        {
            return jsonPlanes;
        }

        return await ObtenerPlanesDesdeAffinityAsync(sponsorId, clavePlanes, cancellationToken);
    }

    /// <summary>
    /// Indica si el JSON de planes representa un array vacío o null (valor devuelto por Redis).
    /// </summary>
    private static bool EsArrayVacioEnRedis(string? jsonPlanes)
    {
        if (string.IsNullOrEmpty(jsonPlanes))
            return false;

        var esArrayVacio = jsonPlanes.Trim() == "[]" || jsonPlanes.Trim() == "null";
        return esArrayVacio;
    }

    /// <summary>
    /// Obtiene el catálogo de planes desde Affinity y lo guarda en caché si la respuesta es válida.
    /// </summary>
    private async Task<string?> ObtenerPlanesDesdeAffinityAsync(long sponsorId, string clavePlanes, CancellationToken cancellationToken)
    {
        try
        {
            var parametrosParaAffinity = new Dictionary<string, string>
            {
                { "sponsor_id", sponsorId.ToString() }
            };

            var jsonPlanes = await _affinityCliente.ObtenerCatalogoAsync(CATALOGO_PLANES, parametrosParaAffinity, cancellationToken);
            
            if (!string.IsNullOrEmpty(jsonPlanes))
            {
                await GuardarPlanesEnCacheAsync(clavePlanes, jsonPlanes, cancellationToken);
                return jsonPlanes;
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener planes desde Affinity", ex);
        }

        return null;
    }

    /// <summary>
    /// Guarda el JSON de planes en caché con TTL de 30 minutos.
    /// </summary>
    private async Task GuardarPlanesEnCacheAsync(string clavePlanes, string jsonPlanes, CancellationToken cancellationToken)
    {
        var ttl = TimeSpan.FromMinutes(30);
        await _cache.GuardarAsync(clavePlanes, jsonPlanes, ttl, cancellationToken);
    }

    /// <summary>
    /// Determina los IDs de grupos de producto a usar (request, filtro por tipo identificación o todos) y si se debe aplicar filtro de tipo de identificación.
    /// </summary>
    private async Task<(List<long> grupos, bool usarFiltroTipoIdentificacion)> ProcesarFiltrosYGruposAsync(string jsonPlanes, ObtenerPlanesConPreciosRequest request)
    {
        var jsonElement = JsonSerializer.Deserialize<JsonElement>(jsonPlanes);
        var planesArray = ExtraerArrayDeJson(jsonElement);
        
        if (planesArray.ValueKind != JsonValueKind.Array)
        {
            return (new List<long>(), false);
        }
        
        var idGruposProducto = request.IdGruposProducto ?? new List<long>();

        if (request.TipoIdentificacion.HasValue)
        {
            var gruposExtraidos = ExtraerGruposDePlanesFiltrados(planesArray, request.TipoIdentificacion.Value, (request.SoloActivos ?? true));
            if (gruposExtraidos.Count == 0)
            {
                // Si no se encuentran grupos con el filtro de tipo de identificación,
                // intentar obtener todos los grupos disponibles (sin filtro)
                var todosLosGrupos = ExtraerTodosLosGruposDisponibles(planesArray, (request.SoloActivos ?? true));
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
            idGruposProducto = ExtraerTodosLosGruposDisponibles(planesArray, (request.SoloActivos ?? true));
            return (idGruposProducto, false);
        }

        // Se proporcionaron grupos explícitamente, no usar filtro de tipoIdentificacion
        return (idGruposProducto, false);
    }

    /// <summary>
    /// Crea un resultado de error con el mensaje indicado.
    /// </summary>
    private static ObtenerPlanesConPreciosResultado CrearResultadoError(string mensaje)
    {
        return new ObtenerPlanesConPreciosResultado(
            Exitoso: false,
            MensajeError: mensaje
        );
    }

    /// <summary>
    /// Construye el resultado exitoso con la respuesta de grupos, planes agrupados y periodicidades.
    /// </summary>
    private static ObtenerPlanesConPreciosResultado CrearResultadoExitoso(
        ObtenerPlanesConPreciosRequest request,
        (bool esValido, string mensaje, string? nombreSponsor) validacionSponsor,
        List<GrupoProductoConPlanesDto> gruposProducto,
        List<PlanAgrupadoDto> planesAgrupados,
        List<long> idGruposProducto,
        List<string> periodicidadesDisponibles)
    {
        var respuesta = CrearRespuestaExitoso(request, validacionSponsor, gruposProducto, planesAgrupados, idGruposProducto, periodicidadesDisponibles);
        return new ObtenerPlanesConPreciosResultado(Exitoso: true, Data: respuesta);
    }

    /// <summary>
    /// Crea el DTO de respuesta exitosa con todos los datos calculados.
    /// </summary>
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

    /// <summary>
    /// Extrae el array de planes desde un JsonElement: array directo, propiedad "datos" o propiedad "data".
    /// </summary>
    private static JsonElement ExtraerArrayDeJson(JsonElement jsonElement)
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
        }
        
        // Si no se puede extraer un array, retornar el elemento original
        // Esto causará un error más adelante, pero al menos tendremos información de diagnóstico
        return jsonElement;
    }

    /// <summary>
    /// Extrae los IDs de grupos de productos de los planes que coinciden con el tipo de identificación y opcionalmente solo activos.
    /// </summary>
    private List<long> ExtraerGruposDePlanesFiltrados(JsonElement planesArray, int tipoIdentificacion, bool soloActivos)
    {
        var grupos = new HashSet<long>();
        var tipoIdentificacionStr = tipoIdentificacion.ToString();

        foreach (var plan in planesArray.EnumerateArray())
        {
            try
            {
                if (!EsPlanValidoParaExtraccion(plan, tipoIdentificacionStr, soloActivos, out var grupoId))
                    continue;

                if (grupoId.HasValue)
                {
                    grupos.Add(grupoId.Value);
                }
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error("Error al procesar plan para extracción de grupos", ex);
            }
        }

        return grupos.ToList();
    }

    /// <summary>
    /// Valida si el plan es activo, cumple el filtro de tipo de identificación y tiene product_group_id; devuelve el grupoId si es válido.
    /// </summary>
    private static bool EsPlanValidoParaExtraccion(JsonElement plan, string tipoIdentificacionStr, bool soloActivos, out long? grupoId)
    {
        grupoId = null;

        if (soloActivos && !EsPlanActivo(plan))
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
    private static List<long> ExtraerTodosLosGruposDisponibles(JsonElement planesArray, bool soloActivos)
    {
        var grupos = new HashSet<long>();

        foreach (var plan in planesArray.EnumerateArray())
        {
            try
            {
                if (soloActivos && !EsPlanActivo(plan))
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
        bool soloActivos,
        CancellationToken cancellationToken)
    {
        try
        {
            var grupos = await ObtenerGruposDesdeCacheAsync(sponsorId, idGrupos, cancellationToken);
            if (grupos.Count > 0)
                return OrdenarGrupos(grupos);

            grupos = await ObtenerGruposDesdePlanesAsync(sponsorId, idGrupos, soloActivos, cancellationToken);
            return OrdenarGrupos(grupos);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener grupos de productos", ex);
            return new List<GrupoProductoConPlanesDto>();
        }
    }

    /// <summary>
    /// Ordena los grupos de producto por Orden y luego por Nombre.
    /// </summary>
    private static List<GrupoProductoConPlanesDto> OrdenarGrupos(List<GrupoProductoConPlanesDto> grupos)
    {
        return grupos.OrderBy(g => g.Orden).ThenBy(g => g.Nombre).ToList();
    }

    /// <summary>
    /// Obtiene los grupos de producto desde la clave de caché de grupos-producto para el sponsor.
    /// </summary>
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

    /// <summary>
    /// Obtiene grupos de producto construyéndolos desde el JSON de planes (fallback cuando no hay caché de grupos).
    /// </summary>
    private async Task<List<GrupoProductoConPlanesDto>> ObtenerGruposDesdePlanesAsync(
        long sponsorId,
        List<long> idGrupos,
        bool soloActivos,
        CancellationToken cancellationToken)
    {
        var clavePlanes = $"affinity:catalogos:planes:sponsor_id={sponsorId}";
        var jsonPlanes = await _cache.ObtenerRawAsync(clavePlanes, cancellationToken);

        if (string.IsNullOrEmpty(jsonPlanes))
            return new List<GrupoProductoConPlanesDto>();

        var jsonElement = JsonSerializer.Deserialize<JsonElement>(jsonPlanes);
        var planesArray = ExtraerArrayDeJson(jsonElement);
        
        if (planesArray.ValueKind != JsonValueKind.Array)
        {
            return new List<GrupoProductoConPlanesDto>();
        }
        
        return ExtraerGruposDesdePlanes(planesArray, idGrupos, soloActivos);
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

    /// <summary>
    /// Procesa un elemento de grupo del JSON: valida ID, extrae metadata y crea el DTO del grupo.
    /// </summary>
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
            _loggerEventGrid.Error("Error al procesar grupo individual", ex);
            return null;
        }
    }

    /// <summary>
    /// Valida que el grupo tenga propiedad "id" y que esté incluido en la lista de IDs solicitados.
    /// </summary>
    private static bool ValidarYExtraerIdGrupo(JsonElement grupo, List<long> idGrupos, out long? id)
    {
        id = null;

        if (!grupo.TryGetProperty("id", out var idProp))
            return false;

        id = ObtenerValorLong(idProp);
        return id.HasValue && idGrupos.Contains(id.Value);
    }

    /// <summary>
    /// Extrae tipoProducto y requiereDigitalizacion desde la propiedad "metadata" del grupo.
    /// </summary>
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

    /// <summary>
    /// Crea un DTO de grupo de producto desde el JsonElement del grupo y la metadata.
    /// </summary>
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
    private List<GrupoProductoConPlanesDto> ExtraerGruposDesdePlanes(JsonElement planesArray, List<long> idGrupos, bool soloActivos)
    {
        var gruposDict = new Dictionary<long, GrupoProductoConPlanesDto>();

        foreach (var plan in planesArray.EnumerateArray())
        {
            try
            {
                if (!ValidarPlanParaExtraccionGrupo(plan, idGrupos, soloActivos, out var grupoId))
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
                _loggerEventGrid.Error("Error al extraer grupo desde plan", ex);
            }
        }

        return gruposDict.Values.ToList();
    }

    /// <summary>
    /// Valida que el plan esté activo (si aplica), tenga product_group_id y que el grupo esté en la lista solicitada.
    /// </summary>
    private static bool ValidarPlanParaExtraccionGrupo(JsonElement plan, List<long> idGrupos, bool soloActivos, out long? grupoId)
    {
        grupoId = null;

        if (soloActivos && !EsPlanActivo(plan))
            return false;

        if (!plan.TryGetProperty(PRODUCT_GROUP_ID, out var groupIdProp))
            return false;

        grupoId = ObtenerValorLong(groupIdProp);
        return grupoId.HasValue && idGrupos.Contains(grupoId.Value);
    }

    /// <summary>
    /// Crea un DTO de grupo de producto a partir de un plan (fallback cuando no hay caché de grupos).
    /// </summary>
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

    /// <summary>
    /// Extrae tipoProducto y requiereDigitalizacion (is_digitalization_required) del plan.
    /// </summary>
    private static GrupoProductoMetadataDto ExtraerMetadataDesdePlan(JsonElement plan)
    {
        string? tipoProducto = ObtenerPropiedad(plan, PLAN_PRODUCT_TYPE_NAME);
        bool? requiereDigitalizacion = ObtenerRequiereDigitalizacion(plan);
        return new GrupoProductoMetadataDto(tipoProducto, requiereDigitalizacion);
    }

    /// <summary>
    /// Obtiene el valor de is_digitalization_required del plan (true, false o null si no está presente).
    /// </summary>
    private static bool? ObtenerRequiereDigitalizacion(JsonElement plan)
    {
        if (!plan.TryGetProperty("is_digitalization_required", out var digitProp))
            return null;
        if (digitProp.ValueKind is JsonValueKind.True or JsonValueKind.False)
            return digitProp.GetBoolean();
        return null;
    }

    /// <summary>
    /// Determina el tipo de cliente (NATURAL o JURIDICO) según plan_product_type_name (PERSONA = NATURAL).
    /// </summary>
    private static string DeterminarTipoClienteDesdePlan(JsonElement plan)
    {
        var tipoProducto = ObtenerPropiedad(plan, PLAN_PRODUCT_TYPE_NAME);
        return tipoProducto?.Equals("PERSONA", StringComparison.OrdinalIgnoreCase) == true
            ? "NATURAL"
            : "JURIDICO";
    }

    /// <summary>
    /// Deserializa el JSON de planes, los procesa por grupo/periodicidad/cobertura y devuelve la lista de PlanAgrupadoDto ordenada.
    /// </summary>
    private List<PlanAgrupadoDto> ProcesarYAgruparPlanes(
        string jsonPlanes,
        List<long> idGruposProducto,
        string? periodicidadFiltro,
        int? tipoIdentificacion = null,
        bool soloActivos = true)
    {
        try
        {
            var jsonElement = JsonSerializer.Deserialize<JsonElement>(jsonPlanes);
            var planesArray = ExtraerArrayDeJson(jsonElement);
            
            if (planesArray.ValueKind != JsonValueKind.Array)
            {
                return new List<PlanAgrupadoDto>();
            }
            
            var tipoIdentificacionStr = tipoIdentificacion?.ToString();
            var planesAgrupados = ProcesarPlanesArray(planesArray, idGruposProducto, periodicidadFiltro, tipoIdentificacionStr, soloActivos);
            return ConstruirYOrdenarPlanes(planesAgrupados);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al procesar y agrupar planes", ex);
            return new List<PlanAgrupadoDto>();
        }
    }

    /// <summary>
    /// Recorre el array de planes y va acumulando precios en builders por producto (clave producto_nombre).
    /// </summary>
    private Dictionary<string, PlanAgrupadoBuilder> ProcesarPlanesArray(
        JsonElement planesArray,
        List<long> idGruposProducto,
        string? periodicidadFiltro,
        string? tipoIdentificacionStr,
        bool soloActivos)
    {
        var planesAgrupados = new Dictionary<string, PlanAgrupadoBuilder>();

        foreach (var plan in planesArray.EnumerateArray())
        {
            try
            {
                ProcesarPlanIndividual(plan, planesAgrupados, idGruposProducto, periodicidadFiltro, tipoIdentificacionStr, soloActivos);
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error("Error al procesar un plan individual", ex);
            }
        }

        return planesAgrupados;
    }

    /// <summary>
    /// Construye cada PlanAgrupadoDto desde los builders y ordena por GrupoProductoId, ProductoId y NombrePlan.
    /// </summary>
    private static List<PlanAgrupadoDto> ConstruirYOrdenarPlanes(Dictionary<string, PlanAgrupadoBuilder> planesAgrupados)
    {
        return planesAgrupados.Values
            .Select(b => b.Construir())
            .OrderBy(p => p.GrupoProductoId)
            .ThenBy(p => p.ProductoId)
            .ThenBy(p => p.NombrePlan)
            .ToList();
    }

    /// <summary>
    /// Valida un plan, extrae su información, obtiene o crea el builder y agrega el detalle de precio según tipo de cobertura y periodicidad.
    /// </summary>
    private static void ProcesarPlanIndividual(
        JsonElement plan,
        Dictionary<string, PlanAgrupadoBuilder> planesAgrupados,
        List<long> idGruposProducto,
        string? periodicidadFiltro,
        string? tipoIdentificacionStr,
        bool soloActivos)
    {
        if (!ValidarPlanBasico(plan, tipoIdentificacionStr, soloActivos))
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

    /// <summary>
    /// Valida que el plan esté activo (si aplica) y cumpla el filtro de tipo de identificación.
    /// </summary>
    private static bool ValidarPlanBasico(JsonElement plan, string? tipoIdentificacionStr, bool soloActivos)
    {
        if (soloActivos && !EsPlanActivo(plan))
            return false;

        if (!string.IsNullOrEmpty(tipoIdentificacionStr) && !CumpleFiltroTipoIdentificacion(plan, tipoIdentificacionStr))
            return false;

        return true;
    }

    /// <summary>
    /// Valida que el plan tenga product_group_id y que esté en la lista de grupos solicitados; devuelve el grupoId.
    /// </summary>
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

    /// <summary>
    /// Obtiene periodicity_name del plan y valida que coincida con el filtro de periodicidad si existe.
    /// </summary>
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

    /// <summary>
    /// Obtiene el builder existente por clave (productoId_nombre) o crea uno nuevo con los datos del plan.
    /// </summary>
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
                RequiereDigitalizacion = ObtenerRequiereDigitalizacion(plan),
                Coverages = planInfo.Coverages,
                AssistanceServices = planInfo.AssistanceServices
            };
            planesAgrupados[claveAgrupacion] = builder;
        }

        return builder;
    }

    /// <summary>
    /// Crea el DTO de detalle de precio para una periodicidad a partir de la información interna del plan.
    /// </summary>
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

    /// <summary>
    /// Comprueba si el plan incluye el tipo de identificación en allowed_identification_types (lista separada por comas).
    /// </summary>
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

    /// <summary>
    /// Valida plan_id y product_id del plan y construye la estructura interna PlanInfoInterno con todos los campos.
    /// </summary>
    private static PlanInfoInterno? ExtraerInformacionPlan(JsonElement plan)
    {
        var ids = ValidarYExtraerIds(plan);
        if (ids == null)
            return null;

        return CrearPlanInfoInterno(plan, ids.Value);
    }

    /// <summary>
    /// Crea la instancia de PlanInfoInterno con datos básicos, edad y servicios extraídos del plan.
    /// </summary>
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

    /// <summary>
    /// Extrae del plan las propiedades básicas: nombres, códigos, precio, periodicidad y tipo de cliente/producto.
    /// </summary>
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

    /// <summary>
    /// Extrae las edades mínima/máxima de ingreso y máxima de permanencia del plan.
    /// </summary>
    private static (int? EdadMinimaIngreso, int? EdadMaximaIngreso, int? EdadMaximaPermanencia) ExtraerPropiedadesEdad(JsonElement plan)
    {
        return (
            EdadMinimaIngreso: (int?)(ObtenerValorLong(plan, "minimum_entry_age")),
            EdadMaximaIngreso: (int?)(ObtenerValorLong(plan, "maximum_entry_age")),
            EdadMaximaPermanencia: (int?)(ObtenerValorLong(plan, "maximum_permanence_age"))
        );
    }

    /// <summary>
    /// Extrae las URLs o datos de coverages y assistance_services del plan.
    /// </summary>
    private static (string? Coverages, string? AssistanceServices) ExtraerServicios(JsonElement plan)
    {
        return (
            Coverages: ExtraerCoverages(plan),
            AssistanceServices: ExtraerAssistanceServices(plan)
        );
    }

    /// <summary>
    /// Valida que el plan tenga plan_id y product_id numéricos mayores a cero; devuelve la tupla o null.
    /// </summary>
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

    /// <summary>
    /// Extrae la propiedad coverages del plan como string o texto raw si no es string.
    /// </summary>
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

    /// <summary>
    /// Extrae la propiedad assistance_services del plan como string o texto raw si no es string.
    /// </summary>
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

    /// <summary>
    /// Determina el tipo de cobertura según is_content_covered e is_structure_covered (Contenido, Estructura o ContenidoEstructura).
    /// </summary>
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

    /// <summary>
    /// Determina el tipo de cliente (NATURAL o JURIDICO) según plan_product_type_name (PERSONA = NATURAL, otro = JURIDICO).
    /// </summary>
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

    /// <summary>
    /// Recorre los planes agrupados y recopila las periodicidades (MENSUAL, ANUAL) presentes en sus variantes.
    /// </summary>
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

    /// <summary>
    /// Indica si el plan tiene al menos una variante con precio mensual (Contenido, Estructura o ContenidoEstructura).
    /// </summary>
    private static bool TienePeriodicidadMensual(PlanAgrupadoDto plan)
    {
        return plan.Variantes.Contenido?.Mensual != null ||
               plan.Variantes.Estructura?.Mensual != null ||
               plan.Variantes.ContenidoEstructura?.Mensual != null;
    }

    /// <summary>
    /// Indica si el plan tiene al menos una variante con precio anual (Contenido, Estructura o ContenidoEstructura).
    /// </summary>
    private static bool TienePeriodicidadAnual(PlanAgrupadoDto plan)
    {
        return plan.Variantes.Contenido?.Anual != null ||
               plan.Variantes.Estructura?.Anual != null ||
               plan.Variantes.ContenidoEstructura?.Anual != null;
    }

    /// <summary>
    /// Valida que el sponsor exista en el catálogo de empresas, esté activo y sea de clasificación sponsor; devuelve nombre si es válido.
    /// </summary>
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
            _loggerEventGrid.Error("Error al validar sponsor", ex);
            return (false, "Error al validar sponsor", null);
        }
    }

    /// <summary>
    /// Extrae el array de empresas: si ya es array lo devuelve; si es objeto busca "datos" o "data".
    /// </summary>
    private static JsonElement? ExtraerArrayDeEmpresas(JsonElement empresasArray)
    {
        if (empresasArray.ValueKind == JsonValueKind.Array)
        {
            return empresasArray;
        }

        if (empresasArray.ValueKind == JsonValueKind.Object)
        {
            return ExtraerArrayDesdeObjeto(empresasArray);
        }

        return null;
    }

    /// <summary>
    /// Intenta extraer un array desde las propiedades "datos" o "data" del objeto de empresas.
    /// </summary>
    private static JsonElement? ExtraerArrayDesdeObjeto(JsonElement empresasArray)
    {
        if (empresasArray.TryGetProperty("datos", out var datosProperty) && datosProperty.ValueKind == JsonValueKind.Array)
        {
            return datosProperty;
        }

        if (empresasArray.TryGetProperty("data", out var dataProperty) && dataProperty.ValueKind == JsonValueKind.Array)
        {
            return dataProperty;
        }

        return null;
    }

    /// <summary>
    /// Obtiene el JSON de empresas desde la clave de caché affinity:catalogos:empresas y lo deserializa.
    /// </summary>
    private async Task<JsonElement?> ObtenerEmpresasDesdeCacheAsync(CancellationToken cancellationToken)
    {
        var claveEmpresas = "affinity:catalogos:empresas";
        var jsonEmpresas = await _cache.ObtenerRawAsync(claveEmpresas, cancellationToken);

        if (string.IsNullOrEmpty(jsonEmpresas))
        {
            return null;
        }

        return JsonSerializer.Deserialize<JsonElement>(jsonEmpresas);
    }

    /// <summary>
    /// Busca el sponsor por id en el array de empresas y valida estado y clasificación; devuelve tupla con resultado y nombre.
    /// </summary>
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

    /// <summary>
    /// Valida que la empresa tenga estado activo y classification_id de sponsor; devuelve el nombre de la empresa si es válida.
    /// </summary>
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

    /// <summary>
    /// Valida que la empresa tenga status activo (según Constantes.Affinity.StatusActivo); si no, devuelve mensaje de error.
    /// </summary>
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

    /// <summary>
    /// Valida que la empresa tenga classification_id igual a Constantes.Affinity.ClassificationIdSponsor.
    /// </summary>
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

    /// <summary>
    /// Obtiene el valor de la propiedad "name" de la empresa.
    /// </summary>
    private static string? ObtenerNombreEmpresa(JsonElement empresa)
    {
        if (empresa.TryGetProperty("name", out var nombre))
        {
            return nombre.GetString();
        }
        return null;
    }

    /// <summary>
    /// Indica si el plan está disponible para formulario (is_available_for_form true o string "true").
    /// </summary>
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

    /// <summary>
    /// Obtiene el valor string de una propiedad del JsonElement; devuelve null si no existe o no es string.
    /// </summary>
    private static string? ObtenerPropiedad(JsonElement elemento, string propiedad)
    {
        if (elemento.TryGetProperty(propiedad, out var prop))
        {
            return prop.ValueKind == JsonValueKind.String ? prop.GetString() : null;
        }
        return null;
    }

    /// <summary>
    /// Obtiene el valor decimal de una propiedad numérica del JsonElement; devuelve null si no existe o no es número.
    /// </summary>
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

    /// <summary>
    /// Obtiene el valor long de una propiedad del JsonElement por nombre; delega en ObtenerValorLong(JsonElement).
    /// </summary>
    private static long? ObtenerValorLong(JsonElement elemento, string propiedad)
    {
        if (elemento.TryGetProperty(propiedad, out var prop))
        {
            return ObtenerValorLong(prop);
        }
        return null;
    }

    /// <summary>
    /// Convierte un JsonElement numérico a long (soporta Int64 y Double).
    /// </summary>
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

    /// <summary>
    /// Tipo de cobertura del plan: solo contenido, solo estructura o contenido y estructura.
    /// </summary>
    private enum TipoCobertura
    {
        /// <summary>Solo contenido (is_content_covered).</summary>
        Contenido,
        /// <summary>Solo estructura (is_structure_covered).</summary>
        Estructura,
        /// <summary>Contenido y estructura.</summary>
        ContenidoEstructura
    }

    /// <summary>
    /// Estructura interna con los datos extraídos de un plan para construir DTOs y builders.
    /// </summary>
    private sealed class PlanInfoInterno
    {
        /// <summary>Identificador del plan.</summary>
        public long PlanId { get; set; }
        /// <summary>Identificador del producto.</summary>
        public long ProductoId { get; set; }
        /// <summary>Nombre del plan.</summary>
        public string? NombrePlan { get; set; }
        /// <summary>Código del plan.</summary>
        public string? CodigoPlan { get; set; }
        /// <summary>Nombre del producto.</summary>
        public string? NombreProducto { get; set; }
        /// <summary>Nombre comercial del producto.</summary>
        public string? NombreComercialProducto { get; set; }
        /// <summary>Código del producto.</summary>
        public string? CodigoProducto { get; set; }
        /// <summary>Precio del plan.</summary>
        public decimal Precio { get; set; }
        /// <summary>Identificador de la periodicidad (ej. MENSUAL, ANUAL).</summary>
        public int PeriodicidadId { get; set; }
        /// <summary>Tipo de cliente (NATURAL/JURIDICO).</summary>
        public string? TipoCliente { get; set; }
        /// <summary>Tipo de producto (ej. PERSONA, BIENES).</summary>
        public string? TipoProducto { get; set; }
        /// <summary>Edad mínima de ingreso.</summary>
        public int? EdadMinimaIngreso { get; set; }
        /// <summary>Edad máxima de ingreso.</summary>
        public int? EdadMaximaIngreso { get; set; }
        /// <summary>Edad máxima de permanencia.</summary>
        public int? EdadMaximaPermanencia { get; set; }
        /// <summary>URL o datos de coberturas.</summary>
        public string? Coverages { get; set; }
        /// <summary>URL o datos de servicios de asistencia.</summary>
        public string? AssistanceServices { get; set; }
    }

    /// <summary>
    /// Acumula los detalles de precio por tipo de cobertura y periodicidad para un mismo producto y construye el PlanAgrupadoDto.
    /// </summary>
    private sealed class PlanAgrupadoBuilder
    {
        /// <summary>Identificador del producto.</summary>
        public long ProductoId { get; set; }
        /// <summary>Nombre del producto.</summary>
        public string? NombreProducto { get; set; }
        /// <summary>Nombre comercial del producto.</summary>
        public string? NombreComercialProducto { get; set; }
        /// <summary>Código del producto.</summary>
        public string? CodigoProducto { get; set; }
        /// <summary>Identificador del grupo de producto.</summary>
        public long GrupoProductoId { get; set; }
        /// <summary>Nombre del grupo de producto.</summary>
        public string? NombreGrupoProducto { get; set; }
        /// <summary>Tipo de cliente (NATURAL/JURIDICO).</summary>
        public string? TipoCliente { get; set; }
        /// <summary>Tipo de producto (ej. PERSONA, BIENES).</summary>
        public string? TipoProducto { get; set; }
        /// <summary>Indica si el plan requiere digitalización.</summary>
        public bool? RequiereDigitalizacion { get; set; }
        /// <summary>URL o datos de coberturas.</summary>
        public string? Coverages { get; set; }
        /// <summary>URL o datos de servicios de asistencia.</summary>
        public string? AssistanceServices { get; set; }

        private DetallePrecioPlanDto? _contenidoMensual;
        private DetallePrecioPlanDto? _contenidoAnual;
        private DetallePrecioPlanDto? _estructuraMensual;
        private DetallePrecioPlanDto? _estructuraAnual;
        private DetallePrecioPlanDto? _contenidoEstructuraMensual;
        private DetallePrecioPlanDto? _contenidoEstructuraAnual;

        /// <summary>
        /// Agrega un detalle de precio en la variante correspondiente al tipo de cobertura y periodicidad (MENSUAL/ANUAL).
        /// </summary>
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

        /// <summary>
        /// Construye el DTO PlanAgrupadoDto con las variantes de precios acumuladas.
        /// </summary>
        /// <returns>Plan agrupado con variantes por tipo de cobertura y periodicidad.</returns>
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
                RequiereDigitalizacion: RequiereDigitalizacion,
                Variantes: variantes,
                Coverages: Coverages,
                AssistanceServices: AssistanceServices
            );
        }
    }
}
