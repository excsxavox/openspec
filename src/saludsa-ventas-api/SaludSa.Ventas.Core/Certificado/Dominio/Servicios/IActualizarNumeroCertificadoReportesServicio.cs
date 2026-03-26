namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para actualizar el número de certificado en las tablas de reportes
/// (sl_rp_hechos_contratos y sl_rp_hechos_cancelaciones)
/// </summary>
public interface IActualizarNumeroCertificadoReportesServicio
{
    /// <summary>
    /// Actualiza el número de certificado en las tablas de reportes basándose en la venta
    /// </summary>
    /// <param name="idVentas">ID de la venta</param>
    /// <param name="numeroCertificado">Número de certificado a actualizar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>True si se actualizó al menos un registro, false en caso contrario</returns>
    Task<bool> ActualizarNumeroCertificadoAsync(
        Guid idVentas,
        string? numeroCertificado,
        CancellationToken cancellationToken = default);
}
