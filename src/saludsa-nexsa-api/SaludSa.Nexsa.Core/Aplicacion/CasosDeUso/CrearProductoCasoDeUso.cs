using SaludSa.Nexsa.Core.Aplicacion.Contratos;
using SaludSa.Nexsa.Core.Dominio.Entidades;
using SaludSa.Nexsa.Core.Puertos;

namespace SaludSa.Nexsa.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear un producto.
/// </summary>
public class CrearProductoCasoDeUso
{
    private readonly IProductoRepositorio _productoRepositorio;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public CrearProductoCasoDeUso(IProductoRepositorio productoRepositorio)
    {
        _productoRepositorio = productoRepositorio ?? throw new ArgumentNullException(nameof(productoRepositorio));
    }

    /// <summary>
    /// Crea un nuevo producto.
    /// </summary>
    /// <param name="solicitud">Datos del producto</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la creación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>DTO del producto creado</returns>
    public async Task<ProductoDto> EjecutarAsync(
        CrearProductoSolicitud solicitud,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        var producto = Producto.Crear(
            solicitud.Nombre,
            solicitud.Codigo,
            solicitud.Precio,
            solicitud.Descripcion,
            usuarioAuditoria);
        var creado = await _productoRepositorio.CrearAsync(producto, cancellationToken);
        return new ProductoDto(
            creado.IdProducto,
            creado.Nombre,
            creado.Codigo,
            creado.Descripcion,
            creado.Precio,
            creado.Activo,
            creado.FechaCreacion,
            creado.FechaModificacion);
    }
}
