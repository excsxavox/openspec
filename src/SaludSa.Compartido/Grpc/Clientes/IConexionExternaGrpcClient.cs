using SaludSa.Compartido.Grpc.ConexionExterna;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Interface del cliente gRPC para consumir el servicio de Conexión Externa
/// </summary>
public interface IConexionExternaGrpcClient
{
    /// <summary>
    /// Obtiene los dependientes de un contrato desde Affinity API (por número de certificado).
    /// </summary>
    /// <param name="numeroCertificado">Número de certificado del documento</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta gRPC con lista de dependientes</returns>
    Task<ObtenerDependientesResponse> ObtenerDependientesAsync(
        string numeroCertificado,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los dependientes de un contrato desde Affinity API por ID de contrato (IdContratoAffinity).
    /// </summary>
    /// <param name="contractId">ID del contrato en Affinity</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta gRPC con lista de dependientes</returns>
    Task<ObtenerDependientesResponse> ObtenerDependientesPorContratoAsync(
        int contractId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los dependientes por IdAffinity del cliente (Clientes.IdAffinity / client_id en Affinity).
    /// </summary>
    /// <param name="clientIdAffinity">ID del cliente en Affinity</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta gRPC con lista de dependientes</returns>
    Task<ObtenerDependientesResponse> ObtenerDependientesPorClienteAsync(
        int clientIdAffinity,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los pagos e instalmentos de un contrato desde Affinity API
    /// </summary>
    /// <param name="idContrato">ID del contrato (número de contrato)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta gRPC con datos de pagos e instalmentos</returns>
    Task<ObtenerPagosInstalmentosResponse> ObtenerPagosInstalmentosAsync(
        string idContrato,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los incidentes de un cliente desde CustomerSupport API
    /// </summary>
    /// <param name="clientId">ID del cliente</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta gRPC con lista de incidentes</returns>
    Task<ObtenerIncidentesCustomerSupportResponse> ObtenerIncidentesCustomerSupportAsync(
        string clientId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el control de calidad de un cliente desde CustomerSupport API
    /// </summary>
    /// <param name="clientId">ID del cliente</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta gRPC con lista de registros de control de calidad</returns>
    Task<ObtenerControlCalidadCustomerSupportResponse> ObtenerControlCalidadCustomerSupportAsync(
        string clientId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene las citas de un cliente desde CustomerSupport API
    /// </summary>
    /// <param name="clientId">ID del cliente</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta gRPC con lista de citas</returns>
    Task<ObtenerCitasCustomerSupportResponse> ObtenerCitasCustomerSupportAsync(
        string clientId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene las gestiones de atención al cliente (customerService) desde CustomerSupport API
    /// </summary>
    /// <param name="clientId">ID del cliente</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta gRPC con lista de gestiones de atención al cliente</returns>
    Task<ObtenerCustomerServiceCustomerSupportResponse> ObtenerCustomerServiceCustomerSupportAsync(
        string clientId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene las gestiones de campaña de bienvenida (welcomeCampaign) desde CustomerSupport API
    /// </summary>
    /// <param name="clientId">ID del cliente</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta gRPC con lista de gestiones de campaña de bienvenida</returns>
    Task<ObtenerWelcomeCampaignCustomerSupportResponse> ObtenerWelcomeCampaignCustomerSupportAsync(
        string clientId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene las cancelaciones de un cliente desde CustomerSupport API
    /// </summary>
    /// <param name="clientId">ID del cliente (IdAffinity)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta gRPC con lista de cancelaciones</returns>
    Task<ObtenerCancelacionesCustomerSupportResponse> ObtenerCancelacionesCustomerSupportAsync(
        string clientId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el nombre de archivo de digitalización por contract_id (API getFileName).
    /// </summary>
    /// <param name="contractId">ID del contrato (IdContratoAffinity de la venta)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta gRPC con exito, mensaje y nombre del archivo</returns>
    Task<ObtenerNombreArchivoDigitalizacionResponse> ObtenerNombreArchivoDigitalizacionAsync(
        int contractId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los productos de requerimiento desde Affinity API
    /// </summary>
    /// <param name="idCompania">ID de compañía (Affinity Company ID)</param>
    /// <param name="identificacion">Identificación del cliente</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta gRPC con lista de productos de requerimiento</returns>
    Task<ObtenerProductosRequerimientoResponse> ObtenerProductosRequerimientoAsync(
        string idCompania,
        string identificacion,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Genera un requerimiento en Affinity API
    /// </summary>
    /// <param name="request">Datos del requerimiento a generar (companyId, identificacion, clientId, etc.)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta gRPC con datos del requerimiento generado</returns>
    Task<GenerarRequerimientoResponse> GenerarRequerimientoAsync(
        GenerarRequerimientoRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los servicios de asistencia por cliente y compañía desde CustomerSupport API (getAssistanceServicesByClientCompany)
    /// </summary>
    /// <param name="clientIdentification">Identificación del cliente</param>
    /// <param name="assistanceCompanyId">ID de la compañía de asistencia</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta gRPC con exito, mensaje y contenido (cuerpo de la respuesta externa)</returns>
    Task<ObtenerServiciosAsistenciaPorClienteCompaniaResponse> ObtenerServiciosAsistenciaPorClienteCompaniaAsync(
        string clientIdentification,
        string assistanceCompanyId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea una solicitud de asistencia en CustomerSupport API (POST api/CustomerSupport/assistanceRequest)
    /// </summary>
    /// <param name="contractId">ID del contrato</param>
    /// <param name="requestTypeId">ID del tipo de solicitud</param>
    /// <param name="userId">ID del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta gRPC con exito, mensaje y contenido (cuerpo con status, data.customer_service_id, error, message)</returns>
    Task<CrearSolicitudAsistenciaCustomerSupportResponse> CrearSolicitudAsistenciaCustomerSupportAsync(
        int contractId,
        int requestTypeId,
        int userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene complaint desde CustomerSupport API (api/CustomerSupport/complaint/{id})
    /// </summary>
    /// <param name="id">ID en la ruta (idAffinity, ej. 1045014)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta gRPC con exito, mensaje y contenido (cuerpo de la respuesta externa)</returns>
    Task<ObtenerComplaintCustomerSupportResponse> ObtenerComplaintCustomerSupportAsync(
        string id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Calcula el incentivo aplicando la regla del Motor de Reglas (ventas y validaciones meta/ganancia/nivel).
    /// Si el Motor de Reglas externo no está configurado en conexion-externa-api, se usa cálculo local POC.
    /// </summary>
    /// <param name="parametrosRegla">Parámetros de la regla (ej. "ventas" -> "25")</param>
    /// <param name="validaciones">Validaciones por nivel con meta, ganancia y nombre de nivel</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta gRPC con exito, mensaje e incentivo calculado</returns>
    Task<CalcularReglaIncentivoResponse> CalcularReglaIncentivoAsync(
        Dictionary<string, string> parametrosRegla,
        IEnumerable<ValidacionReglaItemDto> validaciones,
        CancellationToken cancellationToken = default);
}
