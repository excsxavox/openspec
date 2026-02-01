using SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para gestionar etapas de venta
/// </summary>
public class ServicioEtapaVenta : IServicioEtapaVenta
{
    public ServicioEtapaVenta()
    {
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
            return (false, $"Error al marcar la etapa como completada: {ex.Message}");
        }
    }
}

