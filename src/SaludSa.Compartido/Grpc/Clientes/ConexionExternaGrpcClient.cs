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
    private const string CLAVE_LOG_CLIENT_ID = "ClientId";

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
            throw;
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
            throw;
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
            throw;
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
            throw;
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
            throw;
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
            throw;
        }
    }
}
