using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultar siniestros de un cliente
/// </summary>
public interface IConsultarSiniestrosClienteCasoDeUso
{
    /// <summary>
    /// Ejecuta la consulta de siniestros del cliente
    /// </summary>
    /// <param name="request">Request con idCliente</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Response con la lista de siniestros</returns>
    Task<ConsultarSiniestrosClienteResponse> EjecutarAsync(
        ConsultarSiniestrosClienteRequest request,
        CancellationToken cancellationToken = default);
}
