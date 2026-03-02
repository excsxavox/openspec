namespace SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

/// <summary>
/// Resultado de la consulta api/CustomerSupport/welcomeCampaign?client_id=... (CustomerSupport API)
/// </summary>
public record ObtenerWelcomeCampaignCustomerSupportResultado(bool Exito, string Mensaje, string Contenido);
