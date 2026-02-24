using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Nexsa.Core.Puertos;

namespace SaludSa.Nexsa.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para eliminar (soft delete) un producto.
/// </summary>
public class EliminarProductoCasoDeUso
{
    private readonly IProductoRepositorio _productoRepositorio;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public EliminarProductoCasoDeUso(IProductoRepositorio productoRepositorio)
    {
        _productoRepositorio = productoRepositorio ?? throw new ArgumentNullException(nameof(productoRepositorio));
    }

    /// <summary>
    /// Elimina lógicamente un producto.
    /// </summary>
    /// <param name="idProducto">Identificador del producto</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la eliminación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    public async Task EjecutarAsync(
        Guid idProducto,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        var producto = await _productoRepositorio.ObtenerPorIdAsync(idProducto, cancellationToken);
        if (producto == null)
        {
            throw new EntidadNoEncontradaException("Producto", idProducto);
        }

        producto.MarcarEliminacion(usuarioAuditoria);
        await _productoRepositorio.EliminarAsync(producto, cancellationToken);
    }
}
