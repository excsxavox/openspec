namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para obtener plantillas de certificados desde Affinity
/// </summary>
public interface IServicioAffinityApi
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








