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
/// Caso de uso para obtener productos disponibles según sponsor y grupos de productos
/// </summary>
public class ObtenerProductosCasoDeUso : IObtenerProductosCasoDeUso
{
    private readonly IServicioCache _cache;
    private readonly IMapper _mapper;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtenerProductosCasoDeUso(
        IServicioCache cache,
        IMapper mapper,
        ILoggerPort loggerEventGrid)
    {
        _cache = cache;
        _mapper = mapper;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<ObtenerProductosResultado> EjecutarAsync(
        ObtenerProductosRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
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
                return new ObtenerProductosResultado(
                    Exitoso: false,
                    MensajeError: $"No se encontraron planes disponibles para el sponsor {request.idSponsor}"
                );
            }

            var productos = FiltrarProductosAsync(
                jsonPlanes,
                request.idSponsor,
                request.idGruposProducto);

            // Validar si hay resultados
            if (productos == null || productos.Count == 0)
            {
                return new ObtenerProductosResultado(
                    Exitoso: false,
                    MensajeError: "No se encontraron resultados"
                );
            }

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
            _loggerEventGrid.Error(
                "Error al obtener productos para Sponsor",
                ex,
                new Dictionary<string, string> { { "IdSponsor", request.idSponsor.ToString() } });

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

    private List<ProductoDto> FiltrarProductosAsync(
        string jsonPlanes,
        long sponsorId,
        List<long> idGruposProducto)
    {
        try
        {
            var planesArray = JsonSerializer.Deserialize<JsonElement>(jsonPlanes);
            var productosDict = ProcesarProductos(planesArray, sponsorId, idGruposProducto);
            return OrdenarProductos(productosDict);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al filtrar productos", ex, new Dictionary<string, string>());
            return new List<ProductoDto>();
        }
    }

    private Dictionary<long, ProductoDto> ProcesarProductos(JsonElement planesArray, long sponsorId, List<long> idGruposProducto)
    {
        var productosDict = new Dictionary<long, ProductoDto>();

        foreach (var plan in planesArray.EnumerateArray())
        {
            try
            {
                var producto = ProcesarPlanParaFiltradoProductos(plan, sponsorId, idGruposProducto, productosDict);
                if (producto != null)
                {
                    productosDict[producto.Id] = producto;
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

        return productosDict;
    }

    private static List<ProductoDto> OrdenarProductos(Dictionary<long, ProductoDto> productosDict)
    {
        return productosDict.Values
            .OrderBy(p => p.GrupoProductoId)
            .ThenBy(p => p.Orden)
            .ThenBy(p => p.Nombre)
            .ToList();
    }

    private ProductoDto? ProcesarPlanParaFiltradoProductos(
        JsonElement plan,
        long sponsorId,
        List<long> idGruposProducto,
        Dictionary<long, ProductoDto> productosDict)
    {
        // Los planes ya están filtrados por sponsor en Redis, pero verificamos por seguridad
        if (plan.TryGetProperty("id", out var companyIdProp))
        {
            var companyId = ObtenerValorLong(companyIdProp);
            if (companyId.HasValue && companyId.Value != sponsorId)
                return null;
        }

        if (!plan.TryGetProperty("product_group_id", out var groupIdProp))
            return null;

        var grupoId = ObtenerValorLong(groupIdProp);
        if (!grupoId.HasValue || !idGruposProducto.Contains(grupoId.Value))
            return null;

        if (!EsPlanActivo(plan))
            return null;

        // Obtener product_id para agrupar productos únicos
        if (!plan.TryGetProperty("product_id", out var productIdProp))
            return null;

        var productId = ObtenerValorLong(productIdProp);
        if (!productId.HasValue || productId.Value <= 0 || productosDict.TryGetValue(productId.Value, out _))
            return null;

        try
        {
            return _mapper.Map<ProductoDto>(plan);
        }
        catch (AutoMapper.AutoMapperMappingException)
        {
            return null;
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

    /// <summary>
    /// Obtiene un valor long de un JsonElement que puede ser int o double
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
