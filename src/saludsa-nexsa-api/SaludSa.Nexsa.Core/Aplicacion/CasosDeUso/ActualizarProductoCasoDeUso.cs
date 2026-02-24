using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Nexsa.Core.Aplicacion.Contratos;
using SaludSa.Nexsa.Core.Puertos;

namespace SaludSa.Nexsa.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para actualizar un producto existente.
/// </summary>
public class ActualizarProductoCasoDeUso
{
    private readonly IProductoRepositorio _productoRepositorio;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public ActualizarProductoCasoDeUso(IProductoRepositorio productoRepositorio)
    {
        _productoRepositorio = productoRepositorio ?? throw new ArgumentNullException(nameof(productoRepositorio));
    }

    /// <summary>
    /// Actualiza un producto.
    /// </summary>
    /// <param name="idProducto">Identificador del producto</param>
    /// <param name="solicitud">Datos a actualizar</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la modificación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>DTO del producto actualizado</returns>
    public async Task<ProductoDto> EjecutarAsync(
        Guid idProducto,
        ActualizarProductoSolicitud solicitud,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        var producto = await _productoRepositorio.ObtenerPorIdAsync(idProducto, cancellationToken);
        if (producto == null)
        {
            throw new EntidadNoEncontradaException("Producto", idProducto);
        }

        producto.Actualizar(
            solicitud.Nombre,
            solicitud.Codigo,
            solicitud.Precio,
            solicitud.Descripcion,
            usuarioAuditoria);
        var actualizado = await _productoRepositorio.ActualizarAsync(producto, cancellationToken);
        return new ProductoDto(
            actualizado.IdProducto,
            actualizado.Nombre,
            actualizado.Codigo,
            actualizado.Descripcion,
            actualizado.Precio,
            actualizado.Activo,
            actualizado.FechaCreacion,
            actualizado.FechaModificacion);
    }
}
