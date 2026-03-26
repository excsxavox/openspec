namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Constantes para agregados de totales sobre sl_rp_liquidacion_detalle_pago_producto (alineado al SQL de negocio).
/// </summary>
internal static class DetallePagosTotalesConstantes
{
    /// <summary>ID_ESTADO_DE_PAGO = cobrado (período).</summary>
    internal const int EstadoPagoCobrado = 6;

    /// <summary>ID_ESTADO_DE_PAGO = devolución.</summary>
    internal const int EstadoPagoDevolucion = 64;

    /// <summary>MEDIO_DE_PAGO cuenta.</summary>
    internal const string MedioPagoCuenta = "C";

    /// <summary>MEDIO_DE_PAGO tarjeta.</summary>
    internal const string MedioPagoTarjeta = "T";
}
