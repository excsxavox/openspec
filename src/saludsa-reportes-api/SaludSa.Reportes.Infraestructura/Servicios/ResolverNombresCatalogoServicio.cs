using System.Text.Json;
using Grpc.Core;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Implementación que resuelve IDs de catálogo a nombres legibles usando el API de Catálogos (gRPC).
/// Los IDs pueden coincidir con IdCatalogoDetalles (Guid), Codigo, Orden o CodigoAffinity.
/// </summary>
public class ResolverNombresCatalogoServicio : IResolverNombresCatalogoServicio
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly ICatalogosGrpcClient _catalogosGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del servicio de resolución de nombres desde catálogos.
    /// </summary>
    /// <param name="catalogosGrpcClient">Cliente gRPC de Catálogos para obtener detalles por código.</param>
    /// <param name="loggerEventGrid">Logger para registro de excepciones.</param>
    public ResolverNombresCatalogoServicio(
        ICatalogosGrpcClient catalogosGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _catalogosGrpcClient = catalogosGrpcClient ?? throw new ArgumentNullException(nameof(catalogosGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<string?> ResolverNombresDesdeCatalogoAsync(
        string codigoCatalogo,
        string idsComoString,
        Guid? idEmpresa = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(codigoCatalogo) || string.IsNullOrWhiteSpace(idsComoString))
        {
            return idsComoString;
        }

        try
        {
            var respuesta = await _catalogosGrpcClient.ObtenerCatalogoPorCodigoAsync(
                codigoCatalogo,
                idEmpresa,
                cancellationToken);

            if (!respuesta.Exito || string.IsNullOrEmpty(respuesta.DatosJson))
            {
                return idsComoString;
            }

            var datos = JsonSerializer.Deserialize<CatalogoCompletoDto>(respuesta.DatosJson, JsonOptions);
            if (datos?.Detalles == null || datos.Detalles.Count == 0)
            {
                return idsComoString;
            }

            var ids = idsComoString
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(id => id.Trim())
                .Where(id => !string.IsNullOrEmpty(id))
                .ToList();

            if (ids.Count == 0)
            {
                return idsComoString;
            }

            var nombres = new List<string>();
            foreach (var idBuscado in ids)
            {
                var valor = BuscarValorPorId(datos.Detalles, idBuscado);
                nombres.Add(!string.IsNullOrWhiteSpace(valor) ? valor : idBuscado);
            }

            return nombres.Count > 0 ? string.Join(", ", nombres) : idsComoString;
        }
        catch (JsonException ex)
        {
            _loggerEventGrid.Error("Error al deserializar datos de catálogo para resolución de nombres", ex);
            return idsComoString;
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error("Error gRPC al obtener catálogo para resolución de nombres", ex);
            return idsComoString;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error inesperado al resolver nombres desde catálogo", ex);
            return idsComoString;
        }
    }

    /// <summary>
    /// Busca el Valor (nombre legible) de un detalle por el ID enviado por el frontend.
    /// Orden de coincidencia: IdCatalogoDetalles, Codigo, CodigoAffinity, Orden.
    /// </summary>
    private static string? BuscarValorPorId(IEnumerable<CatalogoDetalleDto> detalles, string idBuscado)
    {
        var detallesActivos = detalles.Where(d => d != null && d.Activo).ToList();
        var idTrim = idBuscado.Trim();

        return BuscarPorIdCatalogoDetalles(detallesActivos, idTrim)
            ?? BuscarPorCodigo(detallesActivos, idTrim)
            ?? BuscarPorCodigoAffinity(detallesActivos, idTrim)
            ?? BuscarPorOrden(detallesActivos, idTrim);
    }

    /// <summary>
    /// Obtiene el valor de visualización de un detalle de catálogo.
    /// </summary>
    /// <param name="detalle">Detalle de catálogo del cual se quiere obtener el texto legible.</param>
    /// <returns>
    /// Valor de visualización a usar en reportes: si <paramref name="detalle"/> es nulo se devuelve null;
    /// si el campo <c>Valor</c> está vacío o en blanco, se devuelve el código; en caso contrario, el valor recortado.
    /// </returns>
    private static string? ObtenerValorDisplay(CatalogoDetalleDto? detalle)
    {
        if (detalle == null)
            return null;
        return string.IsNullOrWhiteSpace(detalle.Valor) ? detalle.Codigo : detalle.Valor.Trim();
    }

    private static string? BuscarPorIdCatalogoDetalles(List<CatalogoDetalleDto> detallesActivos, string idTrim)
    {
        var detalle = detallesActivos.FirstOrDefault(d =>
            d.IdCatalogoDetalles != Guid.Empty &&
            string.Equals(d.IdCatalogoDetalles.ToString(), idTrim, StringComparison.OrdinalIgnoreCase));
        return ObtenerValorDisplay(detalle);
    }

    private static string? BuscarPorCodigo(List<CatalogoDetalleDto> detallesActivos, string idTrim)
    {
        var detalle = detallesActivos.FirstOrDefault(d =>
            !string.IsNullOrWhiteSpace(d.Codigo) &&
            string.Equals(d.Codigo.Trim(), idTrim, StringComparison.OrdinalIgnoreCase));
        return ObtenerValorDisplay(detalle);
    }

    private static string? BuscarPorCodigoAffinity(List<CatalogoDetalleDto> detallesActivos, string idTrim)
    {
        var detalle = detallesActivos.FirstOrDefault(d =>
            !string.IsNullOrWhiteSpace(d.CodigoAffinity) &&
            string.Equals(d.CodigoAffinity.Trim(), idTrim, StringComparison.OrdinalIgnoreCase));
        return ObtenerValorDisplay(detalle);
    }

    private static string? BuscarPorOrden(List<CatalogoDetalleDto> detallesActivos, string idTrim)
    {
        if (!int.TryParse(idTrim, out var orden) || orden < 0)
            return null;
        var detalle = detallesActivos.FirstOrDefault(d => d.Orden == orden);
        return ObtenerValorDisplay(detalle);
    }
}
