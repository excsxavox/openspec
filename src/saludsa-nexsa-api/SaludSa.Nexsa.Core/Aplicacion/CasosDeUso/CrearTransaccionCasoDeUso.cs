using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Nexsa.Core.Aplicacion.Contratos;
using SaludSa.Nexsa.Core.Dominio.Entidades;
using SaludSa.Nexsa.Core.Puertos;

namespace SaludSa.Nexsa.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear una transacción.
/// </summary>
public class CrearTransaccionCasoDeUso
{
    private readonly ITransaccionRepositorio _transaccionRepositorio;
    private readonly IProductoRepositorio _productoRepositorio;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public CrearTransaccionCasoDeUso(
        ITransaccionRepositorio transaccionRepositorio,
        IProductoRepositorio productoRepositorio)
    {
        _transaccionRepositorio = transaccionRepositorio ?? throw new ArgumentNullException(nameof(transaccionRepositorio));
        _productoRepositorio = productoRepositorio ?? throw new ArgumentNullException(nameof(productoRepositorio));
    }

    /// <summary>
    /// Crea una nueva transacción.
    /// </summary>
    public async Task<TransaccionDto> EjecutarAsync(
        CrearTransaccionSolicitud solicitud,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        var producto = await _productoRepositorio.ObtenerPorIdAsync(solicitud.IdProducto, cancellationToken);
        if (producto == null)
        {
            throw new EntidadNoEncontradaException("Producto", solicitud.IdProducto);
        }

        var estado = string.IsNullOrWhiteSpace(solicitud.Estado) ? "Pendiente" : solicitud.Estado;
        var transaccion = Transaccion.Crear(
            solicitud.IdProducto,
            solicitud.Monto,
            solicitud.FechaTransaccion,
            solicitud.Descripcion,
            estado,
            usuarioAuditoria);
        var creada = await _transaccionRepositorio.CrearAsync(transaccion, cancellationToken);
        return new TransaccionDto(
            creada.IdTransaccion,
            creada.IdProducto,
            producto.Nombre,
            creada.Monto,
            creada.FechaTransaccion,
            creada.Descripcion,
            creada.Estado,
            creada.Activo,
            creada.FechaCreacion,
            creada.FechaModificacion);
    }
}
