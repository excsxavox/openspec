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
        int clientTypeId,
        int planId,
        int paymentTypeId,
        CancellationToken cancellationToken = default);
}







