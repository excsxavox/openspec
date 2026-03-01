namespace SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

/// <summary>
/// Resultado de la consulta getAssistanceServicesByClientCompany (CustomerSupport API)
/// </summary>
public record ObtenerServiciosAsistenciaPorClienteCompaniaResultado(
    bool Exito,
    string Mensaje,
    string Contenido);
