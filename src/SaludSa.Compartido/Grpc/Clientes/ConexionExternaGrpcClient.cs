using Grpc.Core;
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
    private const string CLAVE_LOG_ID_COMPANIA = "IdCompania";
    private const string CLAVE_LOG_IDENTIFICACION = "Identificacion";
    private const string CLAVE_LOG_CLIENT_ID = "ClientId";
    private const string CLAVE_LOG_TYPE_REQUIREMENT_ID = "TypeRequirementId";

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
            throw;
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
            throw;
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
            throw;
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
            throw;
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
            throw;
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
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<GenerarRequerimientoResponse> GenerarRequerimientoAsync(
        string companyId,
        string identificacion,
        string clientId,
        string typeRequirementId,
        string requesterTypeId,
        string contractId,
        string relationshipRequester,
        string requesterName,
        string contactPhone,
        string observation,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new GenerarRequerimientoRequest
            {
                CompanyId = companyId,
                Identificacion = identificacion,
                ClientId = clientId,
                TypeRequirementId = typeRequirementId,
                RequesterTypeId = requesterTypeId,
                ContractId = contractId,
                RelationshipRequester = relationshipRequester,
                RequesterName = requesterName,
                ContactPhone = contactPhone,
                Observation = observation ?? string.Empty
            };

            return await _cliente.GenerarRequerimientoAsync(request, cancellationToken: cancellationToken);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al generar requerimiento",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_COMPANIA, companyId },
                    { CLAVE_LOG_IDENTIFICACION, identificacion },
                    { CLAVE_LOG_CLIENT_ID, clientId },
                    { CLAVE_LOG_TYPE_REQUIREMENT_ID, typeRequirementId },
                    { CLAVE_LOG_STATUS, ex.StatusCode.ToString() }
                });
            throw;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al generar requerimiento desde gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_COMPANIA, companyId },
                    { CLAVE_LOG_IDENTIFICACION, identificacion },
                    { CLAVE_LOG_CLIENT_ID, clientId },
                    { CLAVE_LOG_TYPE_REQUIREMENT_ID, typeRequirementId }
                });
            throw;
        }
    }
}
