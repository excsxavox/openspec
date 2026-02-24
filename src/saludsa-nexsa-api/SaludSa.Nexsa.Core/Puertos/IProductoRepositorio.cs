using SaludSa.Nexsa.Core.Aplicacion.Contratos;
using SaludSa.Nexsa.Core.Dominio.Entidades;

namespace SaludSa.Nexsa.Core.Puertos;

/// <summary>
/// Puerto de salida para acceso a datos de productos.
/// </summary>
public interface IProductoRepositorio
{
    /// <summary>
    /// Consulta productos con filtros y paginación.
    /// </summary>
    Task<(List<Producto> Datos, int TotalRegistros)> ConsultarAsync(
        ConsultarProductosRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta productos con filtros sin paginación.
    /// </summary>
    Task<List<Producto>> ConsultarSinPaginacionAsync(
        ConsultarProductosRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un producto por su identificador.
    /// </summary>
    Task<Producto?> ObtenerPorIdAsync(Guid idProducto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea un nuevo producto.
    /// </summary>
    Task<Producto> CrearAsync(Producto producto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza un producto existente.
    /// </summary>
    Task<Producto> ActualizarAsync(Producto producto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina lógicamente (soft delete) un producto.
    /// </summary>
    Task EliminarAsync(Producto producto, CancellationToken cancellationToken = default);
}
