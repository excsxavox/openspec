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
            var validacionSponsor = await ValidacionSponsorHelper.ValidarSponsorAsync(
                request.idSponsor, _cache, _loggerEventGrid, cancellationToken);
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
                request.idGruposProducto,
                (request.SoloActivos ?? true));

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


    private List<ProductoDto> FiltrarProductosAsync(
        string jsonPlanes,
        long sponsorId,
        List<long> idGruposProducto,
        bool soloActivos)
    {
        try
        {
            var planesArray = JsonSerializer.Deserialize<JsonElement>(jsonPlanes);
            var productosDict = ProcesarProductos(planesArray, sponsorId, idGruposProducto, soloActivos);
            return OrdenarProductos(productosDict);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al filtrar productos", ex, new Dictionary<string, string>());
            return new List<ProductoDto>();
        }
    }

    private Dictionary<long, ProductoDto> ProcesarProductos(JsonElement planesArray, long sponsorId, List<long> idGruposProducto, bool soloActivos)
    {
        var productosDict = new Dictionary<long, ProductoDto>();

        foreach (var plan in planesArray.EnumerateArray())
        {
            try
            {
                var producto = ProcesarPlanParaFiltradoProductos(plan, sponsorId, idGruposProducto, productosDict, soloActivos);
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
        Dictionary<long, ProductoDto> productosDict,
        bool soloActivos)
    {
        // Los planes ya están filtrados por sponsor en Redis, pero verificamos por seguridad
        if (plan.TryGetProperty("id", out var companyIdProp))
        {
            var companyId = ValidacionSponsorHelper.ObtenerValorLong(companyIdProp);
            if (companyId.HasValue && companyId.Value != sponsorId)
                return null;
        }

        if (!plan.TryGetProperty("product_group_id", out var groupIdProp))
            return null;

        var grupoId = ValidacionSponsorHelper.ObtenerValorLong(groupIdProp);
        if (!grupoId.HasValue || !idGruposProducto.Contains(grupoId.Value))
            return null;

        if (soloActivos && !ValidacionSponsorHelper.EsPlanActivo(plan))
            return null;

        // Obtener product_id para agrupar productos únicos
        if (!plan.TryGetProperty("product_id", out var productIdProp))
            return null;

        var productId = ValidacionSponsorHelper.ObtenerValorLong(productIdProp);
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

}
