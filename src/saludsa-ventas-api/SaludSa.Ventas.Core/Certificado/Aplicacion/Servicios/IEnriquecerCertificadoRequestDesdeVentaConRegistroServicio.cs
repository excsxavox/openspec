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

    /// <summary>
    /// Registra la venta en Affinity como persona (contratante = titular) y persiste IdContratoAffinity y EstadoAffinity.
    /// Se usa para ventas con grupo nómina u otros flujos donde se debe obtener el estado de contrato como persona.
    /// </summary>
    Task RegistrarVentaEnAffinityComoPersonaAsync(Guid idVentas, CancellationToken cancellationToken = default);
}

