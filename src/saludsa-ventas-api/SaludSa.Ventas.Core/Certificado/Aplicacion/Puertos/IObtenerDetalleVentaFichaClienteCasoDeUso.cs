using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Caso de uso para obtener el detalle de una venta en formato estructurado para el panel "Ver Detalles".
/// Retorna producto, contratante, facturacion, coberturasBeneficios, productoEspecificaciones y bienAsegurado.
/// </summary>
public interface IObtenerDetalleVentaFichaClienteCasoDeUso
{
    /// <summary>
    /// Obtiene el detalle completo de la venta en la estructura solicitada para el panel de detalles.
    /// </summary>
    /// <param name="idCliente">ID del cliente.</param>
    /// <param name="idVenta">ID de la venta (opcional). Si es null, se usa la primera venta completada del cliente.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Detalle de la venta con producto, contratante, facturacion, coberturas, especificaciones y bien asegurado.</returns>
    Task<DetalleVentaFichaClienteResponse> EjecutarAsync(
        Guid idCliente,
        Guid? idVenta,
        CancellationToken cancellationToken = default);
}
