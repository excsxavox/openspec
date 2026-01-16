using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Utilities;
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
    private readonly ILogger<ObtenerPlanesConPreciosCasoDeUso> _logger;

    private const string PERIODICIDAD_MENSUAL = "MENSUAL";
    private const string PERIODICIDAD_ANUAL = "ANUAL";

    public ObtenerPlanesConPreciosCasoDeUso(
        IServicioCache cache,
        ILogger<ObtenerPlanesConPreciosCasoDeUso> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<ObtenerPlanesConPreciosResultado> EjecutarAsync(
        ObtenerPlanesConPreciosRequest request,
        CancellationToken cancellationToken = default)
    {
        try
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

            // 1. Validar sponsor
            var validacionSponsor = await ValidarSponsorAsync(request.IdSponsor, cancellationToken);
            if (!validacionSponsor.esValido)
            {
                return new ObtenerPlanesConPreciosResultado(
                    Exitoso: false,
                    MensajeError: validacionSponsor.mensaje
                );
            }

            // 2. Obtener planes desde caché
            var clavePlanes = $"affinity:catalogos:planes:sponsor_id={request.IdSponsor}";
            var jsonPlanes = await _cache.ObtenerRawAsync(clavePlanes, cancellationToken);

            if (string.IsNullOrEmpty(jsonPlanes))
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                    _logger.LogWarning("Catálogo de planes no disponible en caché para Sponsor {IdSponsor}", request.IdSponsor);
                return new ObtenerPlanesConPreciosResultado(
                    Exitoso: false,
                    MensajeError: $"No se encontraron planes disponibles para el sponsor {request.IdSponsor}"
                );
            }

            // 3. Filtrar planes por tipo de identificación si se especificó y obtener grupos
            var planesArray = JsonSerializer.Deserialize<JsonElement>(jsonPlanes);
            var idGruposProducto = request.IdGruposProducto ?? new List<long>();
            
            // Si se especificó TipoIdentificacion, filtrar y extraer grupos automáticamente
            if (request.TipoIdentificacion.HasValue)
            {
                var gruposExtraidos = ExtraerGruposDePlanesFiltrados(planesArray, request.TipoIdentificacion.Value);
                if (gruposExtraidos.Count == 0)
                {
                    return new ObtenerPlanesConPreciosResultado(
                        Exitoso: false,
                        MensajeError: $"No se encontraron planes disponibles para el tipo de identificación {request.TipoIdentificacion}"
                    );
                }
                
                // Si no se proporcionaron grupos, usar los extraídos
                if (idGruposProducto.Count == 0)
                {
                    idGruposProducto = gruposExtraidos;
                }
            }
            
            // Validar que tengamos grupos para procesar
            if (idGruposProducto.Count == 0)
            {
                return new ObtenerPlanesConPreciosResultado(
                    Exitoso: false,
                    MensajeError: "Debe proporcionar al menos un grupo de productos o un tipo de identificación para filtrar"
                );
            }

            // 4. Procesar y agrupar planes
            var planesAgrupados = ProcesarYAgruparPlanes(
                jsonPlanes,
                request.IdSponsor,
                idGruposProducto,
                request.Periodicidad,
                request.TipoIdentificacion);

            if (planesAgrupados.Count == 0)
            {
                return new ObtenerPlanesConPreciosResultado(
                    Exitoso: false,
                    MensajeError: "No se encontraron planes que coincidan con los criterios de búsqueda"
                );
            }

            // 5. Obtener información completa de los grupos de productos
            var gruposProducto = await ObtenerGruposProductoAsync(
                request.IdSponsor,
                idGruposProducto,
                cancellationToken);

            // 6. Determinar periodicidades disponibles
            var periodicidadesDisponibles = ObtenerPeriodicidadesDisponibles(planesAgrupados);

            var respuesta = new ObtenerPlanesConPreciosResponse(
                IdSponsor: request.IdSponsor,
                NombreSponsor: validacionSponsor.nombreSponsor,
                GruposProducto: gruposProducto,
                PlanesAgrupados: planesAgrupados,
                TotalPlanesUnicos: planesAgrupados.Count,
                PeriodicidadesDisponibles: periodicidadesDisponibles,
                IdGruposConsultados: idGruposProducto,
                TipoIdentificacionFiltrado: request.TipoIdentificacion
            );

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var totalGrupos = gruposProducto.Count;
                var totalPlanes = planesAgrupados.Count;
                _logger.LogInformation(
                    "Planes con precios obtenidos exitosamente. Total grupos: {TotalGrupos}, Total planes: {TotalPlanes}",
                    totalGrupos, totalPlanes);
            }

            return new ObtenerPlanesConPreciosResultado(
                Exitoso: true,
                Data: respuesta
            );
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
                _logger.LogError(ex,
                    "Error al obtener planes con precios para Sponsor {IdSponsor}",
                    request.IdSponsor);

            return new ObtenerPlanesConPreciosResultado(
                Exitoso: false,
                MensajeError: "Error interno al procesar la solicitud",
                Errores: new List<string> { ex.Message }
            );
        }
    }

    /// <summary>
    /// Extrae los IDs de grupos de productos de los planes que coinciden con el tipo de identificación
    /// </summary>
    private List<long> ExtraerGruposDePlanesFiltrados(JsonElement planesArray, int tipoIdentificacion)
    {
        var grupos = new HashSet<long>();
        var tipoIdentificacionStr = tipoIdentificacion.ToString();

        foreach (var plan in planesArray.EnumerateArray())
        {
            try
            {
                if (!EsPlanActivo(plan))
                    continue;

                // Verificar allowed_identification_types
                if (!plan.TryGetProperty("allowed_identification_types", out var allowedTypesProp))
                    continue;

                var allowedTypes = allowedTypesProp.GetString();
                if (string.IsNullOrEmpty(allowedTypes))
                    continue;

                // Parsear el string "1,3" para verificar si contiene el tipo
                var tiposPermitidos = allowedTypes.Split(',').Select(t => t.Trim()).ToList();
                if (!tiposPermitidos.Contains(tipoIdentificacionStr))
                    continue;

                // Extraer el grupo de producto
                if (plan.TryGetProperty("product_group_id", out var groupIdProp))
                {
                    var grupoId = ObtenerValorLong(groupIdProp);
                    if (grupoId.HasValue)
                    {
                        grupos.Add(grupoId.Value);
                    }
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

    /// <summary>
    /// Obtiene la información completa de los grupos de productos desde el caché de grupos-producto
    /// </summary>
    private async Task<List<GrupoProductoConPlanesDto>> ObtenerGruposProductoAsync(
        long sponsorId,
        List<long> idGrupos,
        CancellationToken cancellationToken)
    {
        var grupos = new List<GrupoProductoConPlanesDto>();

        try
        {
            // Intentar obtener grupos desde el caché específico de grupos-producto
            var claveGrupos = $"affinity:catalogos:grupos-producto:sponsor_id={sponsorId}";
            var jsonGrupos = await _cache.ObtenerRawAsync(claveGrupos, cancellationToken);

            if (!string.IsNullOrEmpty(jsonGrupos))
            {
                var gruposData = JsonSerializer.Deserialize<JsonElement>(jsonGrupos);
                
                // El response tiene estructura { data: { grupos: [...] } }
                if (gruposData.TryGetProperty("grupos", out var gruposArray))
                {
                    grupos = ExtraerGruposDesdeJson(gruposArray, idGrupos);
                }
                else if (gruposData.ValueKind == JsonValueKind.Array)
                {
                    grupos = ExtraerGruposDesdeJson(gruposData, idGrupos);
                }
            }

            // Si no se encontraron grupos en el caché específico, extraerlos de los planes
            if (grupos.Count == 0)
            {
                var clavePlanes = $"affinity:catalogos:planes:sponsor_id={sponsorId}";
                var jsonPlanes = await _cache.ObtenerRawAsync(clavePlanes, cancellationToken);

                if (!string.IsNullOrEmpty(jsonPlanes))
                {
                    var planesArray = JsonSerializer.Deserialize<JsonElement>(jsonPlanes);
                    grupos = ExtraerGruposDesdePlanes(planesArray, idGrupos);
                }
            }
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
                _logger.LogWarning(ex, "Error al obtener grupos de productos, se continuará sin información completa de grupos");
        }

        return grupos.OrderBy(g => g.Orden).ThenBy(g => g.Nombre).ToList();
    }

    /// <summary>
    /// Extrae grupos de productos desde el JSON de grupos
    /// </summary>
    private List<GrupoProductoConPlanesDto> ExtraerGruposDesdeJson(JsonElement gruposArray, List<long> idGrupos)
    {
        var grupos = new List<GrupoProductoConPlanesDto>();

        foreach (var grupo in gruposArray.EnumerateArray())
        {
            try
            {
                if (!grupo.TryGetProperty("id", out var idProp))
                    continue;

                var id = ObtenerValorLong(idProp);
                if (!id.HasValue || !idGrupos.Contains(id.Value))
                    continue;

                // Extraer metadata
                GrupoProductoMetadataDto? metadata = null;
                if (grupo.TryGetProperty("metadata", out var metadataProp) && metadataProp.ValueKind == JsonValueKind.Object)
                {
                    string? tipoProducto = null;
                    bool? requiereDigitalizacion = null;

                    if (metadataProp.TryGetProperty("tipoProducto", out var tipoProp))
                        tipoProducto = tipoProp.GetString();

                    if (metadataProp.TryGetProperty("requiereDigitalizacion", out var digitProp))
                        requiereDigitalizacion = digitProp.ValueKind == JsonValueKind.True;

                    metadata = new GrupoProductoMetadataDto(tipoProducto, requiereDigitalizacion);
                }

                var grupoDto = new GrupoProductoConPlanesDto(
                    Id: id.Value,
                    Codigo: ObtenerPropiedad(grupo, "codigo"),
                    Nombre: ObtenerPropiedad(grupo, "nombre") ?? "",
                    Descripcion: ObtenerPropiedad(grupo, "descripcion"),
                    Orden: (int)(ObtenerValorLong(grupo, "orden") ?? 0),
                    Activo: grupo.TryGetProperty("activo", out var activoProp) && activoProp.ValueKind == JsonValueKind.True,
                    TipoCliente: ObtenerPropiedad(grupo, "tipoCliente"),
                    CantidadProductos: (int)(ObtenerValorLong(grupo, "cantidadProductos") ?? 0),
                    Metadata: metadata
                );

                grupos.Add(grupoDto);
            }
            catch (Exception ex)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                    _logger.LogWarning(ex, "Error al procesar grupo de productos");
            }
        }

        return grupos;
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
                if (!EsPlanActivo(plan))
                    continue;

                if (!plan.TryGetProperty("product_group_id", out var groupIdProp))
                    continue;

                var grupoId = ObtenerValorLong(groupIdProp);
                if (!grupoId.HasValue || !idGrupos.Contains(grupoId.Value))
                    continue;

                if (gruposDict.TryGetValue(grupoId.Value, out var existing))
                {
                    // Incrementar contador de productos
                    gruposDict[grupoId.Value] = existing with { CantidadProductos = existing.CantidadProductos + 1 };
                    continue;
                }

                // Extraer metadata desde el plan
                string? tipoProducto = ObtenerPropiedad(plan, "plan_product_type_name");
                bool? requiereDigitalizacion = null;
                if (plan.TryGetProperty("is_digitalization_required", out var digitProp))
                    requiereDigitalizacion = digitProp.ValueKind == JsonValueKind.True;

                var metadata = new GrupoProductoMetadataDto(tipoProducto, requiereDigitalizacion);

                // Determinar tipo de cliente basado en tipo de producto
                var tipoCliente = tipoProducto?.Equals("PERSONA", StringComparison.OrdinalIgnoreCase) == true
                    ? "NATURAL"
                    : "JURIDICO";

                var grupoDto = new GrupoProductoConPlanesDto(
                    Id: grupoId.Value,
                    Codigo: ObtenerPropiedad(plan, "product_code"),
                    Nombre: ObtenerPropiedad(plan, "product_group_name") ?? "",
                    Descripcion: null,
                    Orden: (int)grupoId.Value,
                    Activo: true,
                    TipoCliente: tipoCliente,
                    CantidadProductos: 1,
                    Metadata: metadata
                );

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

    private List<PlanAgrupadoDto> ProcesarYAgruparPlanes(
        string jsonPlanes,
        long sponsorId,
        List<long> idGruposProducto,
        string? periodicidadFiltro,
        int? tipoIdentificacion = null)
    {
        var planesAgrupados = new Dictionary<string, PlanAgrupadoBuilder>();
        var tipoIdentificacionStr = tipoIdentificacion?.ToString();

        try
        {
            var planesArray = JsonSerializer.Deserialize<JsonElement>(jsonPlanes);

            foreach (var plan in planesArray.EnumerateArray())
            {
                try
                {
                    // Verificar que esté activo
                    if (!EsPlanActivo(plan))
                        continue;

                    // Filtrar por tipo de identificación si se especificó
                    if (!string.IsNullOrEmpty(tipoIdentificacionStr))
                    {
                        if (!plan.TryGetProperty("allowed_identification_types", out var allowedTypesProp))
                            continue;

                        var allowedTypes = allowedTypesProp.GetString();
                        if (string.IsNullOrEmpty(allowedTypes))
                            continue;

                        var tiposPermitidos = allowedTypes.Split(',').Select(t => t.Trim()).ToList();
                        if (!tiposPermitidos.Contains(tipoIdentificacionStr))
                            continue;
                    }

                    // Filtrar por grupo de producto
                    if (!plan.TryGetProperty("product_group_id", out var groupIdProp))
                        continue;

                    var grupoId = ObtenerValorLong(groupIdProp);
                    if (!grupoId.HasValue || !idGruposProducto.Contains(grupoId.Value))
                        continue;

                    // Obtener periodicidad
                    var periodicidad = ObtenerPropiedad(plan, "periodicity_name")?.ToUpperInvariant();
                    if (string.IsNullOrEmpty(periodicidad))
                        continue;

                    // Filtrar por periodicidad si se especificó
                    if (!string.IsNullOrEmpty(periodicidadFiltro) && 
                        !periodicidad.Equals(periodicidadFiltro, StringComparison.OrdinalIgnoreCase))
                        continue;

                    // Extraer datos del plan
                    var planInfo = ExtraerInformacionPlan(plan);
                    if (planInfo == null)
                        continue;

                    // Determinar tipo de cobertura
                    var tipoCobertura = DeterminarTipoCobertura(plan);

                    // Crear clave de agrupación por producto + nombre comercial
                    var claveAgrupacion = $"{planInfo.ProductoId}_{planInfo.NombreComercialProducto ?? planInfo.NombreProducto}";

                    if (!planesAgrupados.TryGetValue(claveAgrupacion, out var builder))
                    {
                        builder = new PlanAgrupadoBuilder
                        {
                            ProductoId = planInfo.ProductoId,
                            NombreProducto = planInfo.NombreProducto,
                            NombreComercialProducto = planInfo.NombreComercialProducto,
                            CodigoProducto = planInfo.CodigoProducto,
                            GrupoProductoId = grupoId.Value,
                            NombreGrupoProducto = ObtenerPropiedad(plan, "product_group_name"),
                            TipoCliente = planInfo.TipoCliente,
                            TipoProducto = planInfo.TipoProducto,
                            Coverages = planInfo.Coverages,
                            AssistanceServices = planInfo.AssistanceServices
                        };
                        planesAgrupados[claveAgrupacion] = builder;
                    }

                    // Agregar precio según tipo de cobertura y periodicidad
                    var detallePrecio = new DetallePrecioPlanDto(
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

                    builder.AgregarPrecio(tipoCobertura, periodicidad, detallePrecio);
                }
                catch (Exception ex)
                {
                    if (_logger.IsEnabled(LogLevel.Warning))
                        _logger.LogWarning(ex, "Error al procesar un plan individual");
                    continue;
                }
            }

            return planesAgrupados.Values
                .Select(b => b.Construir())
                .OrderBy(p => p.GrupoProductoId)
                .ThenBy(p => p.ProductoId)
                .ThenBy(p => p.NombrePlan)
                .ToList();
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
                _logger.LogError(ex, "Error al procesar y agrupar planes");
            return new List<PlanAgrupadoDto>();
        }
    }

    private PlanInfoInterno? ExtraerInformacionPlan(JsonElement plan)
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

        // Extraer coverages y assistance_services
        string? coverages = null;
        string? assistanceServices = null;

        // coverages puede venir como string o como JsonElement
        if (plan.TryGetProperty("coverages", out var coveragesProp))
        {
            if (coveragesProp.ValueKind == JsonValueKind.String)
            {
                coverages = coveragesProp.GetString();
            }
            else if (coveragesProp.ValueKind != JsonValueKind.Null && coveragesProp.ValueKind != JsonValueKind.Undefined)
            {
                // Si es otro tipo (array, object), convertir a string
                coverages = coveragesProp.GetRawText();
            }
        }

        // assistance_services puede venir como string o como JsonElement
        if (plan.TryGetProperty("assistance_services", out var assistanceProp))
        {
            if (assistanceProp.ValueKind == JsonValueKind.String)
            {
                assistanceServices = assistanceProp.GetString();
            }
            else if (assistanceProp.ValueKind != JsonValueKind.Null && assistanceProp.ValueKind != JsonValueKind.Undefined)
            {
                // Si es otro tipo (array, object), convertir a string
                assistanceServices = assistanceProp.GetRawText();
            }
        }

        return new PlanInfoInterno
        {
            PlanId = planId.Value,
            ProductoId = productId.Value,
            NombrePlan = ObtenerPropiedad(plan, "plan_name"),
            CodigoPlan = ObtenerPropiedad(plan, "plan_code"),
            NombreProducto = ObtenerPropiedad(plan, "product_name"),
            NombreComercialProducto = ObtenerPropiedad(plan, "comercial_product_name"),
            CodigoProducto = ObtenerPropiedad(plan, "product_code"),
            Precio = ObtenerDecimal(plan, "price") ?? 0,
            PeriodicidadId = (int)(ObtenerValorLong(plan, "periodicity_id") ?? 0),
            TipoCliente = DeterminarTipoCliente(plan),
            TipoProducto = ObtenerPropiedad(plan, "plan_product_type_name"),
            EdadMinimaIngreso = (int?)(ObtenerValorLong(plan, "minimum_entry_age")),
            EdadMaximaIngreso = (int?)(ObtenerValorLong(plan, "maximum_entry_age")),
            EdadMaximaPermanencia = (int?)(ObtenerValorLong(plan, "maximum_permanence_age")),
            Coverages = coverages,
            AssistanceServices = assistanceServices
        };
    }

    private TipoCobertura DeterminarTipoCobertura(JsonElement plan)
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
            return TipoCobertura.ContenidoYEstructura;
        if (contenido)
            return TipoCobertura.Contenido;
        if (estructura)
            return TipoCobertura.Estructura;

        // Si no tiene cobertura específica, tratarlo como contenido por defecto
        return TipoCobertura.Contenido;
    }

    private string? DeterminarTipoCliente(JsonElement plan)
    {
        var tipoProducto = ObtenerPropiedad(plan, "plan_product_type_name");
        if (string.IsNullOrEmpty(tipoProducto))
            return null;

        // PERSONA = NATURAL, BIENES = JURIDICO
        return tipoProducto.Equals("PERSONA", StringComparison.OrdinalIgnoreCase) 
            ? "NATURAL" 
            : "JURIDICO";
    }

    private List<string> ObtenerPeriodicidadesDisponibles(List<PlanAgrupadoDto> planesAgrupados)
    {
        var periodicidades = new HashSet<string>();

        foreach (var plan in planesAgrupados)
        {
            if (plan.Variantes.Contenido?.Mensual != null ||
                plan.Variantes.Estructura?.Mensual != null ||
                plan.Variantes.ContenidoYEstructura?.Mensual != null)
            {
                periodicidades.Add(PERIODICIDAD_MENSUAL);
            }

            if (plan.Variantes.Contenido?.Anual != null ||
                plan.Variantes.Estructura?.Anual != null ||
                plan.Variantes.ContenidoYEstructura?.Anual != null)
            {
                periodicidades.Add(PERIODICIDAD_ANUAL);
            }
        }

        return periodicidades.OrderBy(p => p == PERIODICIDAD_MENSUAL ? 0 : 1).ToList();
    }

    private async Task<(bool esValido, string mensaje, string? nombreSponsor)> ValidarSponsorAsync(
        long sponsorId,
        CancellationToken cancellationToken)
    {
        try
        {
            var claveEmpresas = "affinity:catalogos:empresas";
            var jsonEmpresas = await _cache.ObtenerRawAsync(claveEmpresas, cancellationToken);

            if (string.IsNullOrEmpty(jsonEmpresas))
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                    _logger.LogWarning("Catálogo de empresas no disponible en caché");
                return (false, "Sistema temporalmente no disponible. Intente nuevamente.", null);
            }

            var empresasArray = JsonSerializer.Deserialize<JsonElement>(jsonEmpresas);

            foreach (var empresa in empresasArray.EnumerateArray())
            {
                if (empresa.TryGetProperty("id", out var companyId))
                {
                    var id = ObtenerValorLong(companyId);

                    if (id.HasValue && id.Value == sponsorId)
                    {
                        if (empresa.TryGetProperty("status", out var status))
                        {
                            var estadoStr = status.GetString();
                            if (estadoStr != null && !estadoStr.Equals(Constantes.Affinity.StatusActivo, StringComparison.OrdinalIgnoreCase))
                            {
                                return (false, $"El sponsor {sponsorId} no está activo", null);
                            }
                        }

                        if (empresa.TryGetProperty("classification_id", out var classification))
                        {
                            var classId = ObtenerValorLong(classification);
                            if (!classId.HasValue || classId.Value != Constantes.Affinity.ClassificationIdSponsor)
                            {
                                return (false, $"La empresa {sponsorId} no es un sponsor válido", null);
                            }
                        }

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
            if (_logger.IsEnabled(LogLevel.Error))
                _logger.LogError(ex, "Error al validar sponsor {SponsorId}", sponsorId);
            return (false, "Error al validar sponsor", null);
        }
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
        if (elemento.TryGetProperty(propiedad, out var prop))
        {
            if (prop.ValueKind == JsonValueKind.Number)
            {
                if (prop.TryGetDecimal(out var decimalValue))
                    return decimalValue;
            }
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
        ContenidoYEstructura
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
        private DetallePrecioPlanDto? _contenidoYEstructuraMensual;
        private DetallePrecioPlanDto? _contenidoYEstructuraAnual;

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
                case TipoCobertura.ContenidoYEstructura:
                    if (esMensual)
                        _contenidoYEstructuraMensual = detalle;
                    else
                        _contenidoYEstructuraAnual = detalle;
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
                ContenidoYEstructura: (_contenidoYEstructuraMensual != null || _contenidoYEstructuraAnual != null)
                    ? new PreciosPorPeriodicidadDto(_contenidoYEstructuraMensual, _contenidoYEstructuraAnual)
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
