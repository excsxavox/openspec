using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener la ficha cliente call center.
/// Resuelve IdAffinity desde idCliente en BD y ejecuta la cadena de manejadores (una llamada por cada API externa).
/// </summary>
public interface IObtenerFichaClienteCallCenterCasoDeUso
{
    /// <summary>
    /// Obtiene IdAffinity del cliente en BD y llama a cada API externa (incidentes, cancelaciones, control-calidad, citas, servicio-cliente, welcome-campaign, complaint) con client_id = IdAffinity; devuelve la lista de tipo + dato.
    /// </summary>
    /// <param name="request">Request con IdCliente</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ítems (tipo + data) por cada servicio externo</returns>
    Task<FichaClienteCallCenterRespuesta> EjecutarAsync(
        FichaClienteCallCenterRequest request,
        CancellationToken cancellationToken = default);
}
