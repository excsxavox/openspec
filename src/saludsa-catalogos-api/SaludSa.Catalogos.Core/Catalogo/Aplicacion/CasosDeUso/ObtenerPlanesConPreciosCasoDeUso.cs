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
            _logger.LogInformation(
                "Iniciando obtención de planes con precios. Sponsor: {IdSponsor}, Grupos: {Grupos}, Periodicidad: {Periodicidad}",
                request.IdSponsor, 
                string.Join(",", request.IdGruposProducto),
                request.Periodicidad ?? "TODAS");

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
                _logger.LogWarning("Catálogo de planes no disponible en caché para Sponsor {IdSponsor}", request.IdSponsor);
                return new ObtenerPlanesConPreciosResultado(
                    Exitoso: false,
                    MensajeError: $"No se encontraron planes disponibles para el sponsor {request.IdSponsor}"
                );
            }

            // 3. Procesar y agrupar planes
            var planesAgrupados = ProcesarYAgruparPlanes(
                jsonPlanes,
                request.IdSponsor,
                request.IdGruposProducto,
                request.Periodicidad);

            if (planesAgrupados.Count == 0)
            {
                return new ObtenerPlanesConPreciosResultado(
                    Exitoso: false,
                    MensajeError: "No se encontraron planes que coincidan con los criterios de búsqueda"
                );
            }

            // 4. Determinar periodicidades disponibles
            var periodicidadesDisponibles = ObtenerPeriodicidadesDisponibles(planesAgrupados);

            var respuesta = new ObtenerPlanesConPreciosResponse(
                IdSponsor: request.IdSponsor,
                NombreSponsor: validacionSponsor.nombreSponsor,
                PlanesAgrupados: planesAgrupados,
                TotalPlanesUnicos: planesAgrupados.Count,
                PeriodicidadesDisponibles: periodicidadesDisponibles,
                IdGruposConsultados: request.IdGruposProducto
            );

            _logger.LogInformation(
                "Planes con precios obtenidos exitosamente. Total grupos: {Total}",
                planesAgrupados.Count);

            return new ObtenerPlanesConPreciosResultado(
                Exitoso: true,
                Data: respuesta
            );
        }
        catch (Exception ex)
        {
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

    private List<PlanAgrupadoDto> ProcesarYAgruparPlanes(
        string jsonPlanes,
        long sponsorId,
        List<long> idGruposProducto,
        string? periodicidadFiltro)
    {
        var planesAgrupados = new Dictionary<string, PlanAgrupadoBuilder>();

        try
        {
            var planesArray = JsonSerializer.Deserialize<JsonElement>(jsonPlanes);

            foreach (var plan in planesArray.EnumerateArray())
            {
                try
                {
                    // Filtrar por grupo de producto
                    if (!plan.TryGetProperty("product_group_id", out var groupIdProp))
                        continue;

                    var grupoId = ObtenerValorLong(groupIdProp);
                    if (!grupoId.HasValue || !idGruposProducto.Contains(grupoId.Value))
                        continue;

                    // Verificar que esté activo
                    if (!EsPlanActivo(plan))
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
            _logger.LogError(ex, "Error al validar sponsor {SponsorId}", sponsorId);
            return (false, "Error al validar sponsor", null);
        }
    }

    private bool EsPlanActivo(JsonElement plan)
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

    private string? ObtenerPropiedad(JsonElement elemento, string propiedad)
    {
        if (elemento.TryGetProperty(propiedad, out var prop))
        {
            return prop.ValueKind == JsonValueKind.String ? prop.GetString() : null;
        }
        return null;
    }

    private decimal? ObtenerDecimal(JsonElement elemento, string propiedad)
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

    private long? ObtenerValorLong(JsonElement elemento, string propiedad)
    {
        if (elemento.TryGetProperty(propiedad, out var prop))
        {
            return ObtenerValorLong(prop);
        }
        return null;
    }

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

    // Clases auxiliares internas
    private enum TipoCobertura
    {
        Contenido,
        Estructura,
        ContenidoYEstructura
    }

    private class PlanInfoInterno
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

    private class PlanAgrupadoBuilder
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
