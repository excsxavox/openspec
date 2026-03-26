using AutoMapper;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener planes disponibles según sponsor y productos
/// </summary>
public class ObtenerPlanesCasoDeUso : IObtenerPlanesCasoDeUso
{
    private readonly IServicioCache _cache;
    private readonly IMapper _mapper;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtenerPlanesCasoDeUso(
        IServicioCache cache,
        IMapper mapper,
        ILoggerPort loggerEventGrid)
    {
        _cache = cache;
        _mapper = mapper;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<ObtenerPlanesResultado> EjecutarAsync(
        ObtenerPlanesRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var validacionSponsor = await ValidarSponsorAsync(request.idSponsor, cancellationToken);
            if (!validacionSponsor.esValido)
            {
                return new ObtenerPlanesResultado(
                    Exitoso: false,
                    MensajeError: validacionSponsor.mensaje
                );
            }

            var clavePlanes = $"affinity:catalogos:planes:sponsor_id={request.idSponsor}";
            var jsonPlanes = await _cache.ObtenerRawAsync(clavePlanes, cancellationToken);

            if (string.IsNullOrEmpty(jsonPlanes))
            {
                _loggerEventGrid.Warning(
                    "Catálogo de planes no disponible en caché para Sponsor",
                    new Dictionary<string, string> { { "IdSponsor", request.idSponsor.ToString() } });
                return new ObtenerPlanesResultado(
                    Exitoso: false,
                    MensajeError: $"No se encontraron planes disponibles para el sponsor {request.idSponsor}"
                );
            }

            var planes = FiltrarPlanesAsync(
                jsonPlanes,
                request.idSponsor,
                request.idProductos,
                (request.SoloActivos ?? true));

            _loggerEventGrid.Info(
                "Se encontraron planes para Sponsor",
                new Dictionary<string, string>
                {
                    { "CantidadPlanes", planes.Count.ToString() },
                    { "IdSponsor", request.idSponsor.ToString() }
                });

            // Validar si hay resultados
            if (planes == null || planes.Count == 0)
            {
                return new ObtenerPlanesResultado(
                    Exitoso: false,
                    MensajeError: "No se encontraron resultados"
                );
            }

            var respuesta = new ObtenerPlanesResponse(
                idSponsor: request.idSponsor,
                NombreSponsor: validacionSponsor.nombreSponsor,
                Planes: planes,
                TotalPlanes: planes.Count,
                idProductosConsultados: request.idProductos
            );

            return new ObtenerPlanesResultado(
                Exitoso: true,
                Data: respuesta
            );
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener planes para Sponsor",
                ex,
                new Dictionary<string, string> { { "IdSponsor", request.idSponsor.ToString() } });

            return new ObtenerPlanesResultado(
                Exitoso: false,
                MensajeError: "Error interno al procesar la solicitud",
                Errores: new List<string> { ex.Message }
            );
        }
    }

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

    private List<PlanDto> FiltrarPlanesAsync(
        string jsonPlanes,
        long sponsorId,
        List<long> idProductos,
        bool soloActivos)
    {
        try
        {
            var planesArray = JsonSerializer.Deserialize<JsonElement>(jsonPlanes);
            var planesDict = ProcesarPlanes(planesArray, sponsorId, idProductos, soloActivos);
            return OrdenarPlanes(planesDict);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al filtrar planes", ex, new Dictionary<string, string>());
            return new List<PlanDto>();
        }
    }

    private Dictionary<long, PlanDto> ProcesarPlanes(JsonElement planesArray, long sponsorId, List<long> idProductos, bool soloActivos)
    {
        var planesDict = new Dictionary<long, PlanDto>();
        var planesRechazados = new List<(long? planId, long? productId, string razon)>();

        foreach (var plan in planesArray.EnumerateArray())
        {
            try
            {
                var planDto = ProcesarPlanParaFiltrado(plan, sponsorId, idProductos, soloActivos, out var razonRechazo);
                if (planDto != null && !planesDict.TryGetValue(planDto.Id, out _))
                {
                    planesDict[planDto.Id] = planDto;
                }
                else if (razonRechazo != null)
                {
                    AgregarPlanRechazado(plan, razonRechazo, planesRechazados);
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

        // Log de diagnóstico si no se encontraron planes
        if (planesDict.Count == 0 && planesRechazados.Count > 0)
        {
            var productosBuscados = string.Join(", ", idProductos);
            var primerosRechazos = planesRechazados.Take(10).Select(r => 
                $"plan_id={r.planId}, product_id={r.productId}, razón={r.razon}").ToList();
            
            _loggerEventGrid.Warning(
                "No se encontraron planes después del filtrado",
                new Dictionary<string, string>
                {
                    { "Productos", productosBuscados },
                    { "Total", planesRechazados.Count.ToString() },
                    { "Rechazados", planesRechazados.Count.ToString() },
                    { "PrimerosRechazos", string.Join("; ", primerosRechazos) }
                });
        }

        return planesDict;
    }

    /// <summary>
    /// Agrega un plan rechazado a la lista con información detallada
    /// </summary>
    private static void AgregarPlanRechazado(JsonElement plan, string razonRechazo, List<(long? planId, long? productId, string razon)> planesRechazados)
    {
        var planId = ExtraerPlanId(plan);
        var productId = ExtraerProductId(plan);
        var razonCompleta = EnriquecerRazonRechazo(plan, razonRechazo);
        planesRechazados.Add((planId, productId, razonCompleta));
    }

    /// <summary>
    /// Extrae el plan_id del elemento JSON
    /// </summary>
    private static long? ExtraerPlanId(JsonElement plan)
    {
        if (plan.TryGetProperty("plan_id", out var planIdProp))
        {
            return ObtenerValorLong(planIdProp);
        }
        return null;
    }

    /// <summary>
    /// Extrae el product_id del elemento JSON
    /// </summary>
    private static long? ExtraerProductId(JsonElement plan)
    {
        if (plan.TryGetProperty("product_id", out var productIdProp))
        {
            return ObtenerValorLong(productIdProp);
        }
        return null;
    }

    /// <summary>
    /// Enriquece la razón de rechazo con información adicional si es necesario
    /// </summary>
    private static string EnriquecerRazonRechazo(JsonElement plan, string razonRechazo)
    {
        if (razonRechazo.Contains("no está activo"))
        {
            var valorIsAvailable = ObtenerValorIsAvailableForForm(plan);
            return $"{razonRechazo} (is_available_for_form={valorIsAvailable})";
        }
        return razonRechazo;
    }

    private static List<PlanDto> OrdenarPlanes(Dictionary<long, PlanDto> planesDict)
    {
        return planesDict.Values
            .OrderBy(p => p.GrupoProductoId)
            .ThenBy(p => p.ProductoId)
            .ThenBy(p => p.Orden)
            .ThenBy(p => p.Nombre)
            .ToList();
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

        // Si no tiene el campo, asumir que no está disponible
        return false;
    }

    private static string ObtenerValorIsAvailableForForm(JsonElement plan)
    {
        if (plan.TryGetProperty("is_available_for_form", out var isAvailable))
        {
            if (isAvailable.ValueKind == JsonValueKind.True)
                return "true";
            if (isAvailable.ValueKind == JsonValueKind.False)
                return "false";
            
            var availableStr = isAvailable.GetString();
            return availableStr ?? "null";
        }

        return "no existe";
    }

    /// <summary>
    /// Obtiene un valor long de un JsonElement que puede ser int o double
    /// </summary>
    private PlanDto? ProcesarPlanParaFiltrado(JsonElement plan, long sponsorId, List<long> idProductos, bool soloActivos, out string? razonRechazo)
    {
        razonRechazo = null;

        // Los planes ya están filtrados por sponsor en Redis, pero verificamos por seguridad
        if (plan.TryGetProperty("id", out var companyIdProp))
        {
            var companyId = ObtenerValorLong(companyIdProp);
            if (companyId.HasValue && companyId.Value != sponsorId)
            {
                razonRechazo = $"company_id ({companyId.Value}) != sponsorId ({sponsorId})";
                return null;
            }
        }

        // Filtrar por product_id (no plan_id)
        if (!plan.TryGetProperty("product_id", out var productIdProp))
        {
            razonRechazo = "No tiene product_id";
            return null;
        }

        var productId = ObtenerValorLong(productIdProp);
        if (!productId.HasValue)
        {
            razonRechazo = "product_id es null o inválido";
            return null;
        }

        if (!idProductos.Contains(productId.Value))
        {
            razonRechazo = $"product_id ({productId.Value}) no está en idProductos [{string.Join(", ", idProductos)}]";
            return null;
        }

        if (!plan.TryGetProperty("plan_id", out var planIdProp))
        {
            razonRechazo = "No tiene plan_id";
            return null;
        }

        var planId = ObtenerValorLong(planIdProp);
        if (!planId.HasValue || planId.Value <= 0)
        {
            razonRechazo = $"plan_id es inválido ({planId})";
            return null;
        }

        if (soloActivos && !EsPlanActivo(plan))
        {
            razonRechazo = "Plan no está activo (is_available_for_form != true)";
            return null;
        }

        try
        {
            return _mapper.Map<PlanDto>(plan);
        }
        catch (AutoMapper.AutoMapperMappingException ex)
        {
            razonRechazo = $"Error en mapeo: {ex.Message}";
            return null;
        }
    }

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
