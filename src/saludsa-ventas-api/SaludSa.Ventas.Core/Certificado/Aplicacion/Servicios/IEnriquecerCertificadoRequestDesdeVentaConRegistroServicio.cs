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
    /// Registra la venta en Affinity mediante el mismo flujo que generar certificado (POST sales/person vía catálogos gRPC),
    /// con la misma estructura JSON que generar certificado (persona / sales/person), y persiste
    /// <c>IdContratoAffinity</c> y <c>EstadoAffinity</c> (GUID de ESTADOS_CONTRATO cuando aplica).
    /// </summary>
    /// <param name="idVentas">Venta ya persistida.</param>
    /// <param name="hasDigitalAcceptance">Indica aceptación digital en Affinity.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <param name="usarCuentaPorDefectoSiSinMetodoPagoNomina">Nómina sin débito aún: cuenta placeholder para sales/person.</param>
    Task RegistrarPersonaAffinityYPersistirEnVentaAsync(
        Guid idVentas,
        bool hasDigitalAcceptance,
        CancellationToken cancellationToken = default,
        bool usarCuentaPorDefectoSiSinMetodoPagoNomina = false);

    /// <summary>
    /// Registra la venta en Affinity como persona (contratante = titular) y persiste IdContratoAffinity y EstadoAffinity.
    /// Se usa para ventas con grupo nómina u otros flujos donde se debe obtener el estado de contrato como persona.
    /// </summary>
    Task RegistrarVentaEnAffinityComoPersonaAsync(Guid idVentas, CancellationToken cancellationToken = default);
}

