using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Nexsa.Core.Dominio.Entidades;

/// <summary>
/// Entidad de dominio que representa una transacción asociada a un producto.
/// </summary>
public class Transaccion : EntidadAuditable
{
    /// <summary>
    /// Identificador único de la transacción.
    /// </summary>
    public Guid IdTransaccion { get; private set; }

    /// <summary>
    /// Identificador del producto asociado.
    /// </summary>
    public Guid IdProducto { get; private set; }

    /// <summary>
    /// Monto de la transacción.
    /// </summary>
    public decimal Monto { get; private set; }

    /// <summary>
    /// Fecha de la transacción.
    /// </summary>
    public DateTime FechaTransaccion { get; private set; }

    /// <summary>
    /// Descripción o concepto de la transacción.
    /// </summary>
    public string? Descripcion { get; private set; }

    /// <summary>
    /// Estado de la transacción (ej. Pendiente, Completada, Anulada).
    /// </summary>
    public string Estado { get; private set; } = string.Empty;

    /// <summary>
    /// Navegación al producto.
    /// </summary>
    public virtual Producto? Producto { get; private set; }

    /// <summary>
    /// Constructor para EF Core.
    /// </summary>
    private Transaccion() { }

    /// <summary>
    /// Crea una nueva instancia de transacción.
    /// </summary>
    public static Transaccion Crear(
        Guid idProducto,
        decimal monto,
        DateTime fechaTransaccion,
        string? descripcion,
        string estado,
        string usuarioAuditoria)
    {
        var transaccion = new Transaccion
        {
            IdTransaccion = Guid.NewGuid(),
            IdProducto = idProducto,
            Monto = monto,
            FechaTransaccion = fechaTransaccion,
            Descripcion = descripcion,
            Estado = estado ?? "Pendiente"
        };
        transaccion.MarcarCreacion(usuarioAuditoria);
        return transaccion;
    }

    /// <summary>
    /// Actualiza los datos de la transacción.
    /// </summary>
    public void Actualizar(
        decimal monto,
        DateTime fechaTransaccion,
        string? descripcion,
        string estado,
        string usuarioAuditoria)
    {
        Monto = monto;
        FechaTransaccion = fechaTransaccion;
        Descripcion = descripcion;
        Estado = estado ?? Estado;
        MarcarModificacion(usuarioAuditoria);
    }
}
