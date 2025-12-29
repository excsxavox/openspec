using AutoMapper;
using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Utilities;
using System.Text.Json;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener productos disponibles según sponsor y grupos de productos
/// </summary>
public class ObtenerProductosCasoDeUso : IObtenerProductosCasoDeUso
{
    private readonly IServicioCache _cache;
    private readonly IMapper _mapper;
    private readonly ILogger<ObtenerProductosCasoDeUso> _logger;

    public ObtenerProductosCasoDeUso(
        IServicioCache cache,
        IMapper mapper,
        ILogger<ObtenerProductosCasoDeUso> logger)
    {
        _cache = cache;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<ObtenerProductosResultado> EjecutarAsync(
        ObtenerProductosRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Obteniendo productos para Sponsor {idSponsor}, idGruposProducto: {idGruposProducto}",
                request.idSponsor, string.Join(",", request.idGruposProducto));

            var validacionSponsor = await ValidarSponsorAsync(request.idSponsor, cancellationToken);
            if (!validacionSponsor.esValido)
            {
                return new ObtenerProductosResultado(
                    Exitoso: false,
                    MensajeError: validacionSponsor.mensaje
                );
            }

            var clavePlanes = $"affinity:catalogos:planes:sponsor_id={request.idSponsor}";
            var jsonPlanes = await _cache.ObtenerRawAsync(clavePlanes, cancellationToken);

            if (string.IsNullOrEmpty(jsonPlanes))
            {
                _logger.LogWarning("Catálogo de planes no disponible en caché para Sponsor {idSponsor}", request.idSponsor);
                return new ObtenerProductosResultado(
                    Exitoso: false,
                    MensajeError: $"No se encontraron planes disponibles para el sponsor {request.idSponsor}"
                );
            }

            var productos = await FiltrarProductosAsync(
                jsonPlanes,
                request.idSponsor,
                request.idGruposProducto,
                cancellationToken);

            _logger.LogInformation(
                "Se encontraron {CantidadProductos} productos para Sponsor {idSponsor}",
                productos.Count, request.idSponsor);

            var respuesta = new ObtenerProductosResponse(
                idSponsor: request.idSponsor,
                NombreSponsor: validacionSponsor.nombreSponsor,
                Productos: productos,
                TotalProductos: productos.Count,
                idGruposConsultados: request.idGruposProducto
            );

            return new ObtenerProductosResultado(
                Exitoso: true,
                Data: respuesta
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error al obtener productos para Sponsor {idSponsor}",
                request.idSponsor);

            return new ObtenerProductosResultado(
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

                    if (id == sponsorId)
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
                            if (classId != Constantes.Affinity.ClassificationIdSponsor)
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

    private async Task<List<ProductoDto>> FiltrarProductosAsync(
        string jsonPlanes,
        long sponsorId,
        List<long> idGruposProducto,
        CancellationToken cancellationToken)
    {
        var productosDict = new Dictionary<long, ProductoDto>();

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

                    if (!plan.TryGetProperty("product_group_id", out var groupIdProp))
                        continue;

                    var grupoId = ObtenerValorLong(groupIdProp);
                    if (!grupoId.HasValue || !idGruposProducto.Contains(grupoId.Value))
                        continue;

                    if (!EsPlanActivo(plan))
                        continue;

                    // Obtener product_id para agrupar productos únicos
                    if (!plan.TryGetProperty("product_id", out var productIdProp))
                        continue;

                    var productId = ObtenerValorLong(productIdProp);
                    if (!productId.HasValue || productId.Value <= 0)
                        continue;

                    // Si ya tenemos este producto, saltarlo
                    if (productosDict.ContainsKey(productId.Value))
                        continue;

                    ProductoDto? producto = null;
                    try
                    {
                        producto = _mapper.Map<ProductoDto>(plan);
                    }
                    catch (AutoMapper.AutoMapperMappingException)
                    {
                        continue;
                    }

                    if (producto == null)
                        continue;

                    // Usar product_id como clave, el producto ya tiene grupoProductoId para referencia
                    productosDict[productId.Value] = producto;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error al procesar un plan individual");
                    continue;
                }
            }

            return productosDict.Values
                .OrderBy(p => p.GrupoProductoId)
                .ThenBy(p => p.Orden)
                .ThenBy(p => p.Nombre)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al filtrar productos");
            return new List<ProductoDto>();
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
