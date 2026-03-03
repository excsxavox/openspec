using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultar los sponsors (compañías) asociados a un cliente por su ID.
/// </summary>
public interface IConsultarSponsorsPorClienteCasoDeUso
{
    /// <summary>
    /// Ejecuta la consulta de sponsors del cliente.
    /// </summary>
    /// <param name="request">Request con el ID del cliente.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta con la lista de sponsors (id, nombre y estadísticas titular/contratante).</returns>
    Task<ConsultarSponsorsPorClienteResponse> EjecutarAsync(
        ConsultarSponsorsPorClienteRequest request,
        CancellationToken cancellationToken = default);
}
