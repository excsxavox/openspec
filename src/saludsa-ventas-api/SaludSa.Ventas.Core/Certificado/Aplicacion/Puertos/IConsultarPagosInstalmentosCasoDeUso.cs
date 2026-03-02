using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultar pagos e instalmentos por IdContratoAffinity (API externa).
/// </summary>
public interface IConsultarPagosInstalmentosCasoDeUso
{
    /// <summary>
    /// Ejecuta la consulta de pagos e instalmentos del contrato.
    /// </summary>
    /// <param name="request">Request con IdContratoAffinity.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta con los pagos e instalmentos o Pagos null si no hay datos/error.</returns>
    Task<ConsultarPagosInstalmentosResponse> EjecutarAsync(
        ConsultarPagosInstalmentosRequest request,
        CancellationToken cancellationToken = default);
}
