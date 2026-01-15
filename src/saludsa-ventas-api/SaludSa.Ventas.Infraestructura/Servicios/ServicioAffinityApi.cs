using SaludSa.Compartido.Logging.Abstractions;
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
    private readonly ILoggerPort _loggerEventGrid;

    public ServicioAffinityApi(
        IAffinityApiCliente affinityApiClient,
        ILoggerPort loggerEventGrid)
    {
        _affinityApiClient = affinityApiClient;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<List<string>?> ObtenerPlantillasCertificadoAsync(
        long clientTypeId,
        long planId,
        long paymentTypeId,
        CancellationToken cancellationToken = default)
    {
        var plantillas = await _affinityApiClient.ObtenerPlantillasCertificadoAsync(
            clientTypeId,
            planId,
            paymentTypeId,
            cancellationToken);

        return plantillas;
    }
}
