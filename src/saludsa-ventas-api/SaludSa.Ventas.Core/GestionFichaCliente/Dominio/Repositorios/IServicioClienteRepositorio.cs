using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Dominio.Repositorios;

/// <summary>
/// Puerto de salida para consultar servicios al cliente
/// </summary>
public interface IServicioClienteRepositorio
{
    /// <summary>
    /// Obtiene los servicios al cliente.
    /// Si se proporcionan clientIdentification y assistanceCompanyId, consulta vía gRPC a Conexión Externa (CustomerSupport getAssistanceServicesByClientCompany).
    /// </summary>
    /// <param name="idCliente">ID del cliente (opcional)</param>
    /// <param name="clientIdentification">Identificación del cliente para CustomerSupport (opcional)</param>
    /// <param name="assistanceCompanyId">ID de la compañía de asistencia para CustomerSupport (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Estructura de respuesta CustomerSupport (status, data con spouse y assistances_list, error, message)</returns>
    Task<ServiciosAsistenciaClienteResponse> ConsultarAsync(
        Guid? idCliente,
        string? clientIdentification,
        string? assistanceCompanyId,
        CancellationToken cancellationToken = default);
}
