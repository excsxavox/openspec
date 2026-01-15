using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Clientes;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioAffinityApi
/// Conecta la lógica de negocio con el cliente HTTP de Affinity
/// </summary>
public class ServicioAffinityApi : IServicioAffinityApi
{
    private readonly IAffinityApiCliente _affinityApiClient;
    private readonly ILogger<ServicioAffinityApi> _logger;

    public ServicioAffinityApi(
        IAffinityApiCliente affinityApiClient,
        ILogger<ServicioAffinityApi> logger)
    {
        _affinityApiClient = affinityApiClient;
        _logger = logger;
    }

    public async Task<List<string>?> ObtenerPlantillasCertificadoAsync(
        long clientTypeId,
        long planId,
        long paymentTypeId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Servicio Affinity: Solicitando plantillas - ClientType: {ClientTypeId}, Plan: {PlanId}, PaymentType: {PaymentTypeId}",
            clientTypeId, planId, paymentTypeId);

        var plantillas = await _affinityApiClient.ObtenerPlantillasCertificadoAsync(
            clientTypeId,
            planId,
            paymentTypeId,
            cancellationToken);

        if (plantillas == null || plantillas.Count == 0)
        {
            _logger.LogWarning("Servicio Affinity: No se pudieron obtener las plantillas");
            return null;
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Servicio Affinity: {Count} plantillas obtenidas correctamente", plantillas.Count);
        }
        return plantillas;
    }
}
