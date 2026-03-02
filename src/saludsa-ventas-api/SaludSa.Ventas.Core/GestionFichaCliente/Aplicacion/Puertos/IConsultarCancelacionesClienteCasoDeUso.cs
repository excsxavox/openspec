using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultar cancelaciones de contrato de un cliente
/// </summary>
public interface IConsultarCancelacionesClienteCasoDeUso
{
    /// <summary>
    /// Ejecuta la consulta de cancelaciones del cliente
    /// </summary>
    /// <param name="request">Request con idCliente</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Response con la lista de cancelaciones</returns>
    Task<ConsultarCancelacionesClienteResponse> EjecutarAsync(
        ConsultarCancelacionesClienteRequest request,
        CancellationToken cancellationToken = default);
}
