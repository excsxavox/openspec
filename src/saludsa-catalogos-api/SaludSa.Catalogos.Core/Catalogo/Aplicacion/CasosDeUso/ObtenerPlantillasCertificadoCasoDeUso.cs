using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener plantillas de certificado desde Affinity
/// Usa el mismo servicio de autenticación que se usa para generar el número del certificado
/// </summary>
public class ObtenerPlantillasCertificadoCasoDeUso : IObtenerPlantillasCertificadoCasoDeUso
{
    private readonly IServicioAffinityCliente _affinityCliente;
    private readonly ILogger<ObtenerPlantillasCertificadoCasoDeUso> _logger;

    public ObtenerPlantillasCertificadoCasoDeUso(
        IServicioAffinityCliente affinityCliente,
        ILogger<ObtenerPlantillasCertificadoCasoDeUso> logger)
    {
        _affinityCliente = affinityCliente ?? throw new ArgumentNullException(nameof(affinityCliente));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<ObtenerPlantillasCertificadoResultado> EjecutarAsync(
        ObtenerPlantillasCertificadoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Obteniendo plantillas de certificado desde Affinity - ClientTypeId: {ClientTypeId}, PlanId: {PlanId}, PaymentTypeId: {PaymentTypeId}",
                    request.ClientTypeId, request.PlanId, request.PaymentTypeId);
            }

            var plantillas = await _affinityCliente.ObtenerPlantillasCertificadoAsync(
                request.ClientTypeId,
                request.PlanId,
                request.PaymentTypeId,
                cancellationToken);

            if (plantillas == null || plantillas.Count == 0)
            {
                var mensajeError = $"No se encontraron plantillas de certificado configuradas para ClientTypeId: {request.ClientTypeId}, PlanId: {request.PlanId}, PaymentTypeId: {request.PaymentTypeId}";
                
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning(
                        "No se encontraron plantillas de certificado para ClientTypeId: {ClientTypeId}, PlanId: {PlanId}, PaymentTypeId: {PaymentTypeId}",
                        request.ClientTypeId, request.PlanId, request.PaymentTypeId);
                }

                return new ObtenerPlantillasCertificadoResultado(
                    Exitoso: false,
                    MensajeError: mensajeError
                );
            }

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Plantillas de certificado obtenidas exitosamente - Cantidad: {Cantidad}",
                    plantillas.Count);
            }

            return new ObtenerPlantillasCertificadoResultado(
                Exitoso: true,
                PlantillasHtml: plantillas
            );
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex,
                    "Error al obtener plantillas de certificado desde Affinity para ClientTypeId: {ClientTypeId}, PlanId: {PlanId}, PaymentTypeId: {PaymentTypeId}",
                    request.ClientTypeId, request.PlanId, request.PaymentTypeId);
            }

            return new ObtenerPlantillasCertificadoResultado(
                Exitoso: false,
                MensajeError: $"Error interno al procesar la solicitud: {ex.Message}"
            );
        }
    }
}
