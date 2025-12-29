namespace SaludSa.Ventas.Infraestructura.Clientes;

/// <summary>
/// Interface para cliente HTTP que consume directamente la API de Affinity
/// </summary>
public interface IAffinityApiCliente
{
    /// <summary>
    /// Obtiene las plantillas HTML del certificado desde Affinity
    /// </summary>
    Task<List<string>?> ObtenerPlantillasCertificadoAsync(
        long clientTypeId,
        long planId,
        long paymentTypeId,
        CancellationToken cancellationToken = default);
}








