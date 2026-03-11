using Grpc.Core;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Implementación del cliente gRPC para consumir el servicio de Conexión Externa
/// </summary>
public class ConexionExternaGrpcClient : IConexionExternaGrpcClient
{
    private const string CLAVE_LOG_STATUS = "Status";
    private const string CLAVE_LOG_NUMERO_CERTIFICADO = "NumeroCertificado";
    private const string CLAVE_LOG_ID_CONTRATO = "IdContrato";
    private const string CLAVE_LOG_CLIENT_ID = "ClientId";
    private const string CLAVE_LOG_ID_COMPANIA = "IdCompania";
    private const string CLAVE_LOG_IDENTIFICACION = "Identificacion";
    private const string CLAVE_LOG_TYPE_REQUIREMENT_ID = "TypeRequirementId";
    private const string CLAVE_LOG_CONTRACT_ID = "ContractId";

    private readonly ConexionExternaGrpc.ConexionExternaGrpcClient _cliente;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el cliente gRPC
    /// </summary>
    public ConexionExternaGrpcClient(
        ConexionExternaGrpc.ConexionExternaGrpcClient cliente,
        ILoggerPort loggerEventGrid)
    {
        _cliente = cliente ?? throw new ArgumentNullException(nameof(cliente));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<ObtenerDependientesResponse> ObtenerDependientesAsync(
        string numeroCertificado,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerDependientesRequest
            {
                NumeroCertificado = numeroCertificado
            };

            return await _cliente.ObtenerDependientesAsync(request, cancellationToken: cancellationToken);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener dependientes",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado },
                    { CLAVE_LOG_STATUS, ex.StatusCode.ToString() }
                });
            throw new ErrorOperacionException("Error al obtener dependientes desde Conexion Externa (gRPC).", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al obtener dependientes desde gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado }
                });
            throw new ErrorOperacionException("Error inesperado al obtener dependientes desde Conexion Externa.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<ObtenerDependientesResponse> ObtenerDependientesPorContratoAsync(
        int contractId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerDependientesRequest
            {
                NumeroCertificado = string.Empty,
                ContractId = contractId
            };
            return await _cliente.ObtenerDependientesAsync(request, cancellationToken: cancellationToken);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener dependientes por contrato",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CONTRACT_ID, contractId.ToString() },
                    { CLAVE_LOG_STATUS, ex.StatusCode.ToString() }
                });
            throw new ErrorOperacionException("Error al obtener dependientes por contrato desde Conexion Externa (gRPC).", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al obtener dependientes por contrato desde gRPC",
                ex,
                new Dictionary<string, string> { { CLAVE_LOG_CONTRACT_ID, contractId.ToString() } });
            throw new ErrorOperacionException("Error inesperado al obtener dependientes por contrato desde Conexion Externa.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<ObtenerDependientesResponse> ObtenerDependientesPorClienteAsync(
        int clientIdAffinity,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerDependientesRequest
            {
                NumeroCertificado = string.Empty,
                ContractId = 0,
                ClientId = clientIdAffinity
            };
            return await _cliente.ObtenerDependientesAsync(request, cancellationToken: cancellationToken);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener dependientes por cliente",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, clientIdAffinity.ToString() },
                    { CLAVE_LOG_STATUS, ex.StatusCode.ToString() }
                });
            throw new ErrorOperacionException("Error al obtener dependientes por cliente desde Conexion Externa (gRPC).", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al obtener dependientes por cliente desde gRPC",
                ex,
                new Dictionary<string, string> { { CLAVE_LOG_CLIENT_ID, clientIdAffinity.ToString() } });
            throw new ErrorOperacionException("Error inesperado al obtener dependientes por cliente desde Conexion Externa.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<ObtenerPagosInstalmentosResponse> ObtenerPagosInstalmentosAsync(
        string idContrato,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerPagosInstalmentosRequest
            {
                IdContrato = idContrato
            };

            return await _cliente.ObtenerPagosInstalmentosAsync(request, cancellationToken: cancellationToken);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener pagos",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_CONTRATO, idContrato },
                    { CLAVE_LOG_STATUS, ex.StatusCode.ToString() }
                });
            throw new ErrorOperacionException("Error al obtener pagos e instalmentos desde Conexion Externa (gRPC).", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al obtener pagos desde gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_CONTRATO, idContrato }
                });
            throw new ErrorOperacionException("Error inesperado al obtener pagos desde Conexion Externa.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<ObtenerNombreArchivoDigitalizacionResponse> ObtenerNombreArchivoDigitalizacionAsync(
        int contractId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerNombreArchivoDigitalizacionRequest
            {
                ContractId = contractId
            };

            return await _cliente.ObtenerNombreArchivoDigitalizacionAsync(request, cancellationToken: cancellationToken);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener nombre de archivo de digitalizacion",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CONTRACT_ID, contractId.ToString() },
                    { CLAVE_LOG_STATUS, ex.StatusCode.ToString() }
                });
            throw new ErrorOperacionException("Error al obtener nombre de archivo de digitalizacion desde Conexion Externa (gRPC).", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al obtener nombre de archivo de digitalizacion desde gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CONTRACT_ID, contractId.ToString() }
                });
            throw new ErrorOperacionException("Error inesperado al obtener nombre de archivo de digitalizacion desde Conexion Externa.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<ObtenerIncidentesCustomerSupportResponse> ObtenerIncidentesCustomerSupportAsync(
        string clientId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerIncidentesCustomerSupportRequest
            {
                ClientId = clientId
            };

            return await _cliente.ObtenerIncidentesCustomerSupportAsync(request, cancellationToken: cancellationToken);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener incidentes",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, clientId },
                    { CLAVE_LOG_STATUS, ex.StatusCode.ToString() }
                });
            throw new ErrorOperacionException("Error al obtener incidentes desde Conexion Externa (gRPC).", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al obtener incidentes desde gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, clientId }
                });
            throw new ErrorOperacionException("Error inesperado al obtener incidentes desde Conexion Externa.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<ObtenerControlCalidadCustomerSupportResponse> ObtenerControlCalidadCustomerSupportAsync(
        string clientId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerControlCalidadCustomerSupportRequest
            {
                ClientId = clientId
            };

            return await _cliente.ObtenerControlCalidadCustomerSupportAsync(request, cancellationToken: cancellationToken);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener control de calidad",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, clientId },
                    { CLAVE_LOG_STATUS, ex.StatusCode.ToString() }
                });
            return new ObtenerControlCalidadCustomerSupportResponse
            {
                Exito = false,
                Mensaje = "Error al obtener control de calidad desde Conexion Externa (gRPC)."
            };
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al obtener control de calidad desde gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, clientId }
                });
            return new ObtenerControlCalidadCustomerSupportResponse
            {
                Exito = false,
                Mensaje = "Error inesperado al obtener control de calidad desde Conexion Externa."
            };
        }
    }

    /// <inheritdoc />
    public async Task<ObtenerCitasCustomerSupportResponse> ObtenerCitasCustomerSupportAsync(
        string clientId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerCitasCustomerSupportRequest
            {
                ClientId = clientId
            };

            return await _cliente.ObtenerCitasCustomerSupportAsync(request, cancellationToken: cancellationToken);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener citas",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, clientId },
                    { CLAVE_LOG_STATUS, ex.StatusCode.ToString() }
                });
            throw new ErrorOperacionException("Error al obtener citas desde Conexion Externa (gRPC).", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al obtener citas desde gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, clientId }
                });
            throw new ErrorOperacionException("Error inesperado al obtener citas desde Conexion Externa.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<ObtenerCancelacionesCustomerSupportResponse> ObtenerCancelacionesCustomerSupportAsync(
        string clientId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerCancelacionesCustomerSupportRequest
            {
                ClientId = clientId
            };

            return await _cliente.ObtenerCancelacionesCustomerSupportAsync(request, cancellationToken: cancellationToken);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener cancelaciones CustomerSupport",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, clientId },
                    { CLAVE_LOG_STATUS, ex.StatusCode.ToString() }
                });
            return new ObtenerCancelacionesCustomerSupportResponse
            {
                Exito = false,
                Mensaje = "Error al obtener cancelaciones desde Conexion Externa (gRPC)."
            };
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al obtener cancelaciones desde gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, clientId }
                });
            return new ObtenerCancelacionesCustomerSupportResponse
            {
                Exito = false,
                Mensaje = "Error inesperado al obtener cancelaciones desde Conexion Externa."
            };
        }
    }

    /// <inheritdoc />
    public async Task<ObtenerCustomerServiceCustomerSupportResponse> ObtenerCustomerServiceCustomerSupportAsync(
        string clientId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerCustomerServiceCustomerSupportRequest { ClientId = clientId };
            return await _cliente.ObtenerCustomerServiceCustomerSupportAsync(request, cancellationToken: cancellationToken);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener customer service",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, clientId },
                    { CLAVE_LOG_STATUS, ex.StatusCode.ToString() }
                });
            throw new ErrorOperacionException("Error al obtener customer service desde Conexion Externa (gRPC).", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al obtener customer service desde gRPC",
                ex,
                new Dictionary<string, string> { { CLAVE_LOG_CLIENT_ID, clientId } });
            throw new ErrorOperacionException("Error inesperado al obtener customer service desde Conexion Externa.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<ObtenerWelcomeCampaignCustomerSupportResponse> ObtenerWelcomeCampaignCustomerSupportAsync(
        string clientId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerWelcomeCampaignCustomerSupportRequest
            {
                ClientId = clientId
            };

            return await _cliente.ObtenerWelcomeCampaignCustomerSupportAsync(request, cancellationToken: cancellationToken);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener campaña de bienvenida (welcomeCampaign)",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, clientId },
                    { CLAVE_LOG_STATUS, ex.StatusCode.ToString() }
                });
            return new ObtenerWelcomeCampaignCustomerSupportResponse
            {
                Exito = false,
                Mensaje = "Error al obtener campaña de bienvenida desde Conexion Externa (gRPC)."
            };
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al obtener campaña de bienvenida desde gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, clientId }
                });
            return new ObtenerWelcomeCampaignCustomerSupportResponse
            {
                Exito = false,
                Mensaje = "Error inesperado al obtener campaña de bienvenida desde Conexion Externa."
            };
        }
    }

    /// <inheritdoc />
    public async Task<ObtenerProductosRequerimientoResponse> ObtenerProductosRequerimientoAsync(
        string idCompania,
        string identificacion,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerProductosRequerimientoRequest
            {
                IdCompania = idCompania,
                Identificacion = identificacion
            };

            return await _cliente.ObtenerProductosRequerimientoAsync(request, cancellationToken: cancellationToken);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener productos de requerimiento",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_COMPANIA, idCompania },
                    { CLAVE_LOG_IDENTIFICACION, identificacion },
                    { CLAVE_LOG_STATUS, ex.StatusCode.ToString() }
                });
            throw new ErrorOperacionException("Error al obtener productos de requerimiento desde Conexion Externa (gRPC).", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al obtener productos de requerimiento desde gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_COMPANIA, idCompania },
                    { CLAVE_LOG_IDENTIFICACION, identificacion }
                });
            throw new ErrorOperacionException("Error inesperado al obtener productos de requerimiento desde Conexion Externa.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<GenerarRequerimientoResponse> GenerarRequerimientoAsync(
        GenerarRequerimientoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _cliente.GenerarRequerimientoAsync(request, cancellationToken: cancellationToken);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al generar requerimiento",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_COMPANIA, request.CompanyId },
                    { CLAVE_LOG_IDENTIFICACION, request.Identificacion },
                    { CLAVE_LOG_CLIENT_ID, request.ClientId },
                    { CLAVE_LOG_TYPE_REQUIREMENT_ID, request.TypeRequirementId },
                    { CLAVE_LOG_STATUS, ex.StatusCode.ToString() }
                });
            throw new ErrorOperacionException("Error al generar requerimiento desde Conexion Externa (gRPC).", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al generar requerimiento desde gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_COMPANIA, request.CompanyId },
                    { CLAVE_LOG_IDENTIFICACION, request.Identificacion },
                    { CLAVE_LOG_CLIENT_ID, request.ClientId },
                    { CLAVE_LOG_TYPE_REQUIREMENT_ID, request.TypeRequirementId }
                });
            throw new ErrorOperacionException("Error inesperado al generar requerimiento desde Conexion Externa.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<ObtenerServiciosAsistenciaPorClienteCompaniaResponse> ObtenerServiciosAsistenciaPorClienteCompaniaAsync(
        string clientIdentification,
        string assistanceCompanyId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerServiciosAsistenciaPorClienteCompaniaRequest
            {
                ClientIdentification = clientIdentification,
                AssistanceCompanyId = assistanceCompanyId
            };

            return await _cliente.ObtenerServiciosAsistenciaPorClienteCompaniaAsync(request, cancellationToken: cancellationToken);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener servicios de asistencia por cliente y compañía",
                ex,
                new Dictionary<string, string>
                {
                    { "ClientIdentification", clientIdentification },
                    { "AssistanceCompanyId", assistanceCompanyId },
                    { CLAVE_LOG_STATUS, ex.StatusCode.ToString() }
                });
            throw new ErrorOperacionException("Error al obtener servicios de asistencia desde Conexion Externa (gRPC).", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al obtener servicios de asistencia desde gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { "ClientIdentification", clientIdentification },
                    { "AssistanceCompanyId", assistanceCompanyId }
                });
            throw new ErrorOperacionException("Error inesperado al obtener servicios de asistencia desde Conexion Externa.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<CrearSolicitudAsistenciaCustomerSupportResponse> CrearSolicitudAsistenciaCustomerSupportAsync(
        int contractId,
        int requestTypeId,
        int userId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new CrearSolicitudAsistenciaCustomerSupportRequest
            {
                ContractId = contractId,
                RequestTypeId = requestTypeId,
                UserId = userId
            };
            return await _cliente.CrearSolicitudAsistenciaCustomerSupportAsync(request, cancellationToken: cancellationToken);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al crear solicitud de asistencia",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CONTRACT_ID, contractId.ToString() },
                    { "RequestTypeId", requestTypeId.ToString() },
                    { "UserId", userId.ToString() },
                    { CLAVE_LOG_STATUS, ex.StatusCode.ToString() }
                });
            throw new ErrorOperacionException("Error al crear solicitud de asistencia desde Conexion Externa (gRPC).", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al crear solicitud de asistencia desde gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CONTRACT_ID, contractId.ToString() },
                    { "RequestTypeId", requestTypeId.ToString() },
                    { "UserId", userId.ToString() }
                });
            throw new ErrorOperacionException("Error inesperado al crear solicitud de asistencia desde Conexion Externa.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<ObtenerComplaintCustomerSupportResponse> ObtenerComplaintCustomerSupportAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerComplaintCustomerSupportRequest { Id = id };
            return await _cliente.ObtenerComplaintCustomerSupportAsync(request, cancellationToken: cancellationToken);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener complaint",
                ex,
                new Dictionary<string, string>
                {
                    { "Id", id },
                    { CLAVE_LOG_STATUS, ex.StatusCode.ToString() }
                });
            throw new ErrorOperacionException("Error al obtener complaint desde Conexion Externa (gRPC).", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al obtener complaint desde gRPC",
                ex,
                new Dictionary<string, string> { { "Id", id } });
            throw new ErrorOperacionException("Error inesperado al obtener complaint desde Conexion Externa.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<CalcularReglaIncentivoResponse> CalcularReglaIncentivoAsync(
        Dictionary<string, string> parametrosRegla,
        IEnumerable<ValidacionReglaItemDto> validaciones,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new CalcularReglaIncentivoRequest();
            foreach (var kvp in parametrosRegla)
            {
                request.ParametrosRegla[kvp.Key] = kvp.Value;
            }
            request.Validaciones.AddRange(validaciones);

            return await _cliente.CalcularReglaIncentivoAsync(request, cancellationToken: cancellationToken);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al calcular regla incentivo",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_STATUS, ex.StatusCode.ToString() }
                });
            throw new ErrorOperacionException("Error al calcular regla incentivo desde Conexion Externa (gRPC).", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al calcular regla incentivo desde gRPC",
                ex,
                new Dictionary<string, string>());
            throw new ErrorOperacionException("Error inesperado al calcular regla incentivo desde Conexion Externa.", ex);
        }
    }
}
