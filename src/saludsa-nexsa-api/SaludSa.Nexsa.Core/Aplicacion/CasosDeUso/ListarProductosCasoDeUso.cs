using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Nexsa.Core.Aplicacion.Contratos;
using SaludSa.Nexsa.Core.Dominio.Entidades;
using SaludSa.Nexsa.Core.Puertos;

namespace SaludSa.Nexsa.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para listar productos con filtros dinámicos y paginación opcional.
/// </summary>
public class ListarProductosCasoDeUso
{
    private readonly IProductoRepositorio _productoRepositorio;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public ListarProductosCasoDeUso(IProductoRepositorio productoRepositorio)
    {
        _productoRepositorio = productoRepositorio ?? throw new ArgumentNullException(nameof(productoRepositorio));
    }

    /// <summary>
    /// Ejecuta la consulta de productos.
    /// </summary>
    /// <param name="request">Filtros de la consulta</param>
    /// <param name="pagina">Página (opcional, null si no hay paginación)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    public async Task<RespuestaConsultaRepositorio<ProductoDto>> EjecutarAsync(
        ConsultarProductosRequest request,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        if (pagina.HasValue && tamanoPagina.HasValue)
        {
            var (datos, totalRegistros) = await _productoRepositorio.ConsultarAsync(
                request, pagina.Value, tamanoPagina.Value, cancellationToken);
            var dtos = datos.Select(MapearADto).ToList();
            return RespuestaConsultaRepositorio<ProductoDto>.ConPaginacion(
                dtos, totalRegistros, pagina.Value, tamanoPagina.Value);
        }

        var lista = await _productoRepositorio.ConsultarSinPaginacionAsync(request, cancellationToken);
        var items = lista.Select(MapearADto).ToList();
        return RespuestaConsultaRepositorio<ProductoDto>.SinPaginacion(items);
    }

    private static ProductoDto MapearADto(Producto p) =>
        new(
            p.IdProducto,
            p.Nombre,
            p.Codigo,
            p.Descripcion,
            p.Precio,
            p.Activo,
            p.FechaCreacion,
            p.FechaModificacion
        );
}
