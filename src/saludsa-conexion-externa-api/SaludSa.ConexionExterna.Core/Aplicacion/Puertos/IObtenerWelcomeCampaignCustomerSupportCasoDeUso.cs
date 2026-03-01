using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener welcome campaign desde CustomerSupport API (api/CustomerSupport/welcomeCampaign?client_id=...)
/// </summary>
public interface IObtenerWelcomeCampaignCustomerSupportCasoDeUso
    : ICasoDeUso<string, ObtenerWelcomeCampaignCustomerSupportResultado>
{
}
