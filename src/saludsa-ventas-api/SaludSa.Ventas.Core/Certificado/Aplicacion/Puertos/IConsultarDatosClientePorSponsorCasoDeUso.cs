using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultar datos de cliente por sponsor.
/// </summary>
public interface IConsultarDatosClientePorSponsorCasoDeUso
{
    /// <summary>
    /// Ejecuta la consulta de datos de cliente por sponsor.
    /// </summary>
    /// <param name="request">Request con número de identificación y/o idSponsor.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta con clientes por sponsor y lista de sponsors.</returns>
    Task<ConsultarDatosClientePorSponsorResponse> EjecutarAsync(
        ConsultarDatosClientePorSponsorRequest request,
        CancellationToken cancellationToken = default);
}
