using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultar controles de calidad de un cliente
/// </summary>
public interface IConsultarControlCalidadClienteCasoDeUso
{
    /// <summary>
    /// Ejecuta la consulta de controles de calidad del cliente
    /// </summary>
    /// <param name="request">Request con idCliente</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Response con la lista de controles de calidad</returns>
    Task<ConsultarControlCalidadClienteResponse> EjecutarAsync(
        ConsultarControlCalidadClienteRequest request,
        CancellationToken cancellationToken = default);
}
