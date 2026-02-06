using System.Text.Json;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioAffinityApi
/// Usa Catalogos vía gRPC para obtener plantillas, reutilizando la misma autenticación que se usa para generar el número del certificado
/// </summary>
public class ServicioAffinityApi : IServicioAffinityApi
{
    private readonly ICatalogosGrpcClient _catalogosGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public ServicioAffinityApi(
        ICatalogosGrpcClient catalogosGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _catalogosGrpcClient = catalogosGrpcClient ?? throw new ArgumentNullException(nameof(catalogosGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<List<string>?> ObtenerPlantillasCertificadoAsync(
        long clientTypeId,
        long planId,
        long paymentTypeId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var respuestaGrpc = await _catalogosGrpcClient.ObtenerPlantillasCertificadoAsync(
                clientTypeId,
                planId,
                paymentTypeId,
                cancellationToken);

            if (!respuestaGrpc.Exito || string.IsNullOrWhiteSpace(respuestaGrpc.DatosJson))
            {
                _loggerEventGrid.Error(
                    "Error al obtener plantillas de certificado desde Catalogos vía gRPC",
                    null,
                    new Dictionary<string, string>
                    {
                        { "ClientTypeId", clientTypeId.ToString() },
                        { "PlanId", planId.ToString() },
                        { "PaymentTypeId", paymentTypeId.ToString() },
                        { "Mensaje", respuestaGrpc.Mensaje ?? "N/A" }
                    });
                return null;
            }

            // Deserializar el JSON array de plantillas
            var plantillas = JsonSerializer.Deserialize<List<string>>(respuestaGrpc.DatosJson, JsonOptions);

            return plantillas;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener plantillas de certificado desde Catalogos vía gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { "ClientTypeId", clientTypeId.ToString() },
                    { "PlanId", planId.ToString() },
                    { "PaymentTypeId", paymentTypeId.ToString() }
                });
            return null;
        }
    }
}
