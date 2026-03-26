namespace SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

/// <summary>
/// Resultado de la consulta getAssistanceServicesByClientCompany (CustomerSupport API)
/// </summary>
public record ObtenerServiciosAsistenciaPorClienteCompaniaResultado(
    bool Exito,
    string Mensaje,
    string Contenido);

/// <summary>
/// Resultado de la creación de solicitud de asistencia (CustomerSupport API POST assistanceRequest)
/// </summary>
public record CrearSolicitudAsistenciaCustomerSupportResultado(
    bool Exito,
    string Mensaje,
    string Contenido);
