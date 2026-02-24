using SaludSa.Nexsa.Core.Aplicacion.Contratos;
using SaludSa.Nexsa.Core.Puertos;

namespace SaludSa.Nexsa.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener una transacción por su identificador.
/// </summary>
public class ObtenerTransaccionPorIdCasoDeUso
{
    private readonly ITransaccionRepositorio _transaccionRepositorio;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public ObtenerTransaccionPorIdCasoDeUso(ITransaccionRepositorio transaccionRepositorio)
    {
        _transaccionRepositorio = transaccionRepositorio ?? throw new ArgumentNullException(nameof(transaccionRepositorio));
    }

    /// <summary>
    /// Obtiene una transacción por ID.
    /// </summary>
    /// <returns>DTO de la transacción o null si no existe</returns>
    public async Task<TransaccionDto?> EjecutarAsync(Guid idTransaccion, CancellationToken cancellationToken = default)
    {
        var transaccion = await _transaccionRepositorio.ObtenerPorIdAsync(idTransaccion, cancellationToken);
        if (transaccion == null)
        {
            return null;
        }

        return new TransaccionDto(
            transaccion.IdTransaccion,
            transaccion.IdProducto,
            transaccion.Producto?.Nombre,
            transaccion.Monto,
            transaccion.FechaTransaccion,
            transaccion.Descripcion,
            transaccion.Estado,
            transaccion.Activo,
            transaccion.FechaCreacion,
            transaccion.FechaModificacion);
    }
}
