using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Certificado.Dominio.Puertos;
using SaludSa.Ventas.Infraestructura.Clientes;

namespace SaludSa.Ventas.Infraestructura.Adaptadores;

/// <summary>
/// Adaptador que implementa el puerto IAffinityApiPort
/// Conecta la lógica de negocio con el cliente HTTP de Affinity
/// </summary>
public class AffinityApiAdapter : IAffinityApiPort
{
    private readonly IAffinityApiClient _affinityApiClient;
    private readonly ILogger<AffinityApiAdapter> _logger;

    public AffinityApiAdapter(
        IAffinityApiClient affinityApiClient,
        ILogger<AffinityApiAdapter> logger)
    {
        _affinityApiClient = affinityApiClient;
        _logger = logger;
    }

    public async Task<List<string>?> ObtenerPlantillasCertificadoAsync(
        int clientTypeId,
        int planId,
        int paymentTypeId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Adaptador Affinity: Solicitando plantillas - ClientType: {ClientTypeId}, Plan: {PlanId}, PaymentType: {PaymentTypeId}",
            clientTypeId, planId, paymentTypeId);

        var plantillas = await _affinityApiClient.ObtenerPlantillasCertificadoAsync(
            clientTypeId,
            planId,
            paymentTypeId,
            cancellationToken);

        if (plantillas == null || plantillas.Count == 0)
        {
            _logger.LogWarning("Adaptador Affinity: No se pudieron obtener las plantillas");
            return null;
        }

        _logger.LogInformation("Adaptador Affinity: {Count} plantillas obtenidas correctamente", plantillas.Count);
        return plantillas;
    }
}

