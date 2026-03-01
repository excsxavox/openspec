using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CadenaResponsabilidad;

/// <summary>
/// Puerto de un eslabón de la cadena de responsabilidad para ficha cliente call center.
/// Cada manejador llama a una API externa (CustomerSupport) con client_id = idAffinity y devuelve un ítem (tipo + dato).
/// </summary>
public interface IFichaClienteCallCenterManejador
{
    /// <summary>
    /// Llama al servicio externo correspondiente con client_id = idAffinity y devuelve un ítem (tipo + data).
    /// Siempre devuelve un ítem; si la API falla o devuelve vacío/null, devuelve ítem con datos vacíos o de error para que el flujo continúe.
    /// </summary>
    /// <param name="idAffinity">ID del cliente en Affinity (client_id en las APIs externas)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Ítem con Tipo y Data (nunca null)</returns>
    Task<FichaClienteCallCenterItem> ObtenerItemAsync(
        string idAffinity,
        CancellationToken cancellationToken = default);
}
