using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Nexsa.Core.Puertos;

namespace SaludSa.Nexsa.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para eliminar (soft delete) una transacción.
/// </summary>
public class EliminarTransaccionCasoDeUso
{
    private readonly ITransaccionRepositorio _transaccionRepositorio;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public EliminarTransaccionCasoDeUso(ITransaccionRepositorio transaccionRepositorio)
    {
        _transaccionRepositorio = transaccionRepositorio ?? throw new ArgumentNullException(nameof(transaccionRepositorio));
    }

    /// <summary>
    /// Elimina lógicamente una transacción.
    /// </summary>
    public async Task EjecutarAsync(
        Guid idTransaccion,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        var transaccion = await _transaccionRepositorio.ObtenerPorIdAsync(idTransaccion, cancellationToken);
        if (transaccion == null)
        {
            throw new EntidadNoEncontradaException("Transaccion", idTransaccion);
        }

        transaccion.MarcarEliminacion(usuarioAuditoria);
        await _transaccionRepositorio.EliminarAsync(transaccion, cancellationToken);
    }
}
