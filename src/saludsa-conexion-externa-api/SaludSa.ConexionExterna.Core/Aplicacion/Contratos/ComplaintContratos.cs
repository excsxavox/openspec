namespace SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

/// <summary>
/// Resultado de la consulta api/CustomerSupport/complaint/{id} (CustomerSupport API)
/// </summary>
public record ObtenerComplaintCustomerSupportResultado(bool Exito, string Mensaje, string Contenido);
