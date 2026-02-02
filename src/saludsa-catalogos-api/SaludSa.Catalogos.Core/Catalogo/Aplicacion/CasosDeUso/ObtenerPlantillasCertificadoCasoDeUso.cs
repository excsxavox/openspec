using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener plantillas de certificado desde Affinity
/// Usa el mismo servicio de autenticación que se usa para generar el número del certificado
/// </summary>
public class ObtenerPlantillasCertificadoCasoDeUso : IObtenerPlantillasCertificadoCasoDeUso
{
    private readonly IServicioAffinityCliente _affinityCliente;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtenerPlantillasCertificadoCasoDeUso(
        IServicioAffinityCliente affinityCliente,
        ILoggerPort loggerEventGrid)
    {
        _affinityCliente = affinityCliente ?? throw new ArgumentNullException(nameof(affinityCliente));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<ObtenerPlantillasCertificadoResultado> EjecutarAsync(
        ObtenerPlantillasCertificadoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info(
                "Obteniendo plantillas de certificado desde Affinity",
                new Dictionary<string, string>
                {
                    { "ClientTypeId", request.ClientTypeId.ToString() },
                    { "PlanId", request.PlanId.ToString() },
                    { "PaymentTypeId", request.PaymentTypeId.ToString() }
                });

            var plantillas = await _affinityCliente.ObtenerPlantillasCertificadoAsync(
                request.ClientTypeId,
                request.PlanId,
                request.PaymentTypeId,
                cancellationToken);

            if (plantillas == null || plantillas.Count == 0)
            {
                var mensajeError = $"No se encontraron plantillas de certificado configuradas para ClientTypeId: {request.ClientTypeId}, PlanId: {request.PlanId}, PaymentTypeId: {request.PaymentTypeId}";
                
                _loggerEventGrid.Warning(
                    "No se encontraron plantillas de certificado",
                    new Dictionary<string, string>
                    {
                        { "ClientTypeId", request.ClientTypeId.ToString() },
                        { "PlanId", request.PlanId.ToString() },
                        { "PaymentTypeId", request.PaymentTypeId.ToString() }
                    });

                return new ObtenerPlantillasCertificadoResultado(
                    Exitoso: false,
                    MensajeError: mensajeError
                );
            }

            _loggerEventGrid.Info(
                "Plantillas de certificado obtenidas exitosamente",
                new Dictionary<string, string> { { "Cantidad", plantillas.Count.ToString() } });

            return new ObtenerPlantillasCertificadoResultado(
                Exitoso: true,
                PlantillasHtml: plantillas
            );
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener plantillas de certificado desde Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { "ClientTypeId", request.ClientTypeId.ToString() },
                    { "PlanId", request.PlanId.ToString() },
                    { "PaymentTypeId", request.PaymentTypeId.ToString() }
                });

            return new ObtenerPlantillasCertificadoResultado(
                Exitoso: false,
                MensajeError: $"Error interno al procesar la solicitud: {ex.Message}"
            );
        }
    }
}
