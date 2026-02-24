using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Nexsa.Core.Aplicacion.Contratos;
using SaludSa.Nexsa.Core.Puertos;

namespace SaludSa.Nexsa.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para actualizar una transacción existente.
/// </summary>
public class ActualizarTransaccionCasoDeUso
{
    private readonly ITransaccionRepositorio _transaccionRepositorio;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public ActualizarTransaccionCasoDeUso(ITransaccionRepositorio transaccionRepositorio)
    {
        _transaccionRepositorio = transaccionRepositorio ?? throw new ArgumentNullException(nameof(transaccionRepositorio));
    }

    /// <summary>
    /// Actualiza una transacción.
    /// </summary>
    public async Task<TransaccionDto> EjecutarAsync(
        Guid idTransaccion,
        ActualizarTransaccionSolicitud solicitud,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        var transaccion = await _transaccionRepositorio.ObtenerPorIdAsync(idTransaccion, cancellationToken);
        if (transaccion == null)
        {
            throw new EntidadNoEncontradaException("Transaccion", idTransaccion);
        }

        transaccion.Actualizar(
            solicitud.Monto,
            solicitud.FechaTransaccion,
            solicitud.Descripcion,
            solicitud.Estado,
            usuarioAuditoria);
        var actualizada = await _transaccionRepositorio.ActualizarAsync(transaccion, cancellationToken);
        return new TransaccionDto(
            actualizada.IdTransaccion,
            actualizada.IdProducto,
            actualizada.Producto?.Nombre,
            actualizada.Monto,
            actualizada.FechaTransaccion,
            actualizada.Descripcion,
            actualizada.Estado,
            actualizada.Activo,
            actualizada.FechaCreacion,
            actualizada.FechaModificacion);
    }
}
