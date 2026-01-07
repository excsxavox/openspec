namespace SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios;

/// <summary>
/// Servicio para gestionar etapas de venta
/// </summary>
public interface IServicioEtapaVenta
{
    /// <summary>
    /// Marca la etapa de digitalización como completada
    /// </summary>
    Task<(bool Exito, string? MensajeError)> MarcarEtapaDigitalizacionCompletadaAsync(
        Guid idVenta,
        Guid idCertificado,
        CancellationToken cancellationToken = default);
}

