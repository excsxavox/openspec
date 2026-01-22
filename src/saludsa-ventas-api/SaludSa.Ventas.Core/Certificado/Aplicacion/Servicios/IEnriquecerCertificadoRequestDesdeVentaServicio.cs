using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para enriquecer un GenerarCertificadoRequest desde los datos de una venta existente
/// </summary>
public interface IEnriquecerCertificadoRequestDesdeVentaServicio
{
    /// <summary>
    /// Enriquece un GenerarCertificadoRequest con todos los datos obtenidos desde la venta y sus relaciones.
    /// El IdAffinity se obtiene desde CompaniaNegocio usando el IdCompania de la venta mediante gRPC.
    /// </summary>
    Task<GenerarCertificadoRequest> EnriquecerDesdeVentaAsync(
        GenerarCertificadoDesdeVentaRequest request,
        CancellationToken cancellationToken = default);
}
