namespace SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

/// <summary>
/// Resultado de la consulta api/CustomerSupport/customerService?client_id=... (CustomerSupport API)
/// </summary>
public record ObtenerCustomerServiceCustomerSupportResultado(bool Exito, string Mensaje, string Contenido);
