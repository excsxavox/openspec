using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio/caso de uso para enriquecer un GenerarCertificadoRequest desde una venta con registro en Affinity.
/// Consulta el catálogo de planes para determinar si usar registrar-persona o registrar-bienes.
/// Obtiene el número de certificado y el id de contrato desde Affinity.
/// </summary>
public interface IEnriquecerCertificadoRequestDesdeVentaConRegistroServicio
{
    /// <summary>
    /// Enriquece un GenerarCertificadoRequest desde una venta con registro en Affinity.
    /// </summary>
    Task<GenerarCertificadoRequest> EnriquecerDesdeVentaConRegistroAsync(
        GenerarCertificadoDesdeVentaRequest request,
        Guid? idUsuario,
        Guid? idCompaniaDelToken,
        CancellationToken cancellationToken = default);
}

