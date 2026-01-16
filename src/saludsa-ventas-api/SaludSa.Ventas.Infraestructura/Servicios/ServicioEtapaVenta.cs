using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para gestionar etapas de venta
/// </summary>
public class ServicioEtapaVenta : IServicioEtapaVenta
{
    private readonly ILogger<ServicioEtapaVenta> _logger;

    public ServicioEtapaVenta(ILogger<ServicioEtapaVenta> logger)
    {
        _logger = logger;
    }

    public async Task<(bool Exito, string? MensajeError)> MarcarEtapaDigitalizacionCompletadaAsync(
        Guid idVenta,
        Guid idCertificado,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // La implementación actual retorna éxito sin actualizar estado

            return (true, null);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
                _logger.LogError(ex,
                    "Error al marcar etapa de digitalizacion como completada. IdVenta: {IdVenta}, IdCertificado: {IdCertificado}",
                    idVenta, idCertificado);
            return (false, $"Error al marcar la etapa como completada: {ex.Message}");
        }
    }
}

