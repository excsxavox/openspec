using AutoMapper;
using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Utilities;
using System.Text.Json;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener planes disponibles según sponsor y productos
/// </summary>
public class ObtenerPlanesCasoDeUso : IObtenerPlanesCasoDeUso
{
    private readonly IServicioCache _cache;
    private readonly IMapper _mapper;
    private readonly ILogger<ObtenerPlanesCasoDeUso> _logger;

    public ObtenerPlanesCasoDeUso(
        IServicioCache cache,
        IMapper mapper,
        ILogger<ObtenerPlanesCasoDeUso> logger)
    {
        _cache = cache;
        _mapper = mapper;
        _logger = logger;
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
                _logger.LogWarning("Catálogo de planes no disponible en caché para Sponsor {idSponsor}", request.idSponsor);
                return new ObtenerPlanesResultado(
                    Exitoso: false,
                    MensajeError: $"No se encontraron planes disponibles para el sponsor {request.idSponsor}"
                );
            }

            var planes = await FiltrarPlanesAsync(
                jsonPlanes,
                request.idSponsor,
                request.idProductos,
                cancellationToken);

            _logger.LogInformation(
                "Se encontraron {CantidadPlanes} planes para Sponsor {idSponsor}",
                planes.Count, request.idSponsor);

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
            _logger.LogError(ex,
                "Error al obtener planes para Sponsor {idSponsor}",
                request.idSponsor);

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

    private async Task<List<PlanDto>> FiltrarPlanesAsync(
        string jsonPlanes,
        long sponsorId,
        List<long> idProductos,
        CancellationToken cancellationToken)
    {
        var planesDict = new Dictionary<long, PlanDto>();

        try
        {
            var planesArray = JsonSerializer.Deserialize<JsonElement>(jsonPlanes);

            foreach (var plan in planesArray.EnumerateArray())
            {
                try
                {
                    // Los planes ya están filtrados por sponsor en Redis, pero verificamos por seguridad
                    if (plan.TryGetProperty("id", out var companyIdProp))
                    {
                        var companyId = ObtenerValorLong(companyIdProp);
                        if (companyId.HasValue && companyId.Value != sponsorId)
                            continue;
                    }

                    // Filtrar por product_id (no plan_id)
                    if (!plan.TryGetProperty("product_id", out var productIdProp))
                        continue;

                    var productId = ObtenerValorLong(productIdProp);
                    if (!productId.HasValue || !idProductos.Contains(productId.Value))
                        continue;

                    if (!plan.TryGetProperty("plan_id", out var planIdProp))
                        continue;

                    var planId = ObtenerValorLong(planIdProp);
                    if (!planId.HasValue || planId.Value <= 0)
                        continue;

                    if (!EsPlanActivo(plan))
                        continue;

                    PlanDto? planDto = null;
                    try
                    {
                        planDto = _mapper.Map<PlanDto>(plan);
                    }
                    catch (AutoMapper.AutoMapperMappingException)
                    {
                        continue;
                    }

                    if (planDto == null)
                        continue;

                    // Usar plan_id como clave, el plan ya tiene productoId y grupoProductoId para referencia
                    if (!planesDict.ContainsKey(planDto.Id))
                    {
                        planesDict[planDto.Id] = planDto;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error al procesar un plan individual");
                    continue;
                }
            }

            return planesDict.Values
                .OrderBy(p => p.GrupoProductoId)
                .ThenBy(p => p.ProductoId)
                .ThenBy(p => p.Orden)
                .ThenBy(p => p.Nombre)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al filtrar planes");
            return new List<PlanDto>();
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

    /// <summary>
    /// Obtiene un valor long de un JsonElement que puede ser int o double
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
