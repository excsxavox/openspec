using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para obtener los servicios de asistencia por cliente y compañía desde CustomerSupport API (getAssistanceServicesByClientCompany) vía Conexión Externa gRPC.
/// </summary>
public interface IServicioServiciosAsistenciaPorClienteCompania
{
    /// <summary>
    /// Obtiene los servicios de asistencia de un cliente por identificación y ID de compañía de asistencia.
    /// </summary>
    /// <param name="identificacionCliente">Identificación del cliente (clientIdentification).</param>
    /// <param name="idCompaniaAsistencia">ID de la compañía de asistencia (assistanceCompanyId).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta tipada con status, data (spouse, assistances_list), error y message, o null si hay error o datos inválidos.</returns>
    Task<ServiciosAsistenciaClienteResponse?> ObtenerServiciosAsistenciaAsync(
        string identificacionCliente,
        string idCompaniaAsistencia,
        CancellationToken cancellationToken = default);
}
