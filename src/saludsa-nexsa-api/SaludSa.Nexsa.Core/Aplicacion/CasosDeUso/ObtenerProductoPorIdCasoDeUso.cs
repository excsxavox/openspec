using SaludSa.Nexsa.Core.Aplicacion.Contratos;
using SaludSa.Nexsa.Core.Puertos;

namespace SaludSa.Nexsa.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un producto por su identificador.
/// </summary>
public class ObtenerProductoPorIdCasoDeUso
{
    private readonly IProductoRepositorio _productoRepositorio;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public ObtenerProductoPorIdCasoDeUso(IProductoRepositorio productoRepositorio)
    {
        _productoRepositorio = productoRepositorio ?? throw new ArgumentNullException(nameof(productoRepositorio));
    }

    /// <summary>
    /// Obtiene un producto por ID.
    /// </summary>
    /// <returns>DTO del producto o null si no existe</returns>
    public async Task<ProductoDto?> EjecutarAsync(Guid idProducto, CancellationToken cancellationToken = default)
    {
        var producto = await _productoRepositorio.ObtenerPorIdAsync(idProducto, cancellationToken);
        if (producto == null)
        {
            return null;
        }

        return new ProductoDto(
            producto.IdProducto,
            producto.Nombre,
            producto.Codigo,
            producto.Descripcion,
            producto.Precio,
            producto.Activo,
            producto.FechaCreacion,
            producto.FechaModificacion);
    }
}
