using Grpc.Core;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Implementación del cliente gRPC para consumir el servicio de Conexión Externa
/// </summary>
public class ConexionExternaGrpcClient : IConexionExternaGrpcClient
{
    private const string CLAVE_LOG_STATUS = "Status";
    private const string CLAVE_LOG_NUMERO_CERTIFICADO = "NumeroCertificado";
    private const string CLAVE_LOG_ID_CONTRATO = "IdContrato";
    private const string CLAVE_LOG_MENSAJE = "Mensaje";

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
    public async Task<List<DependienteExternoDto>> ObtenerDependientesAsync(
        string numeroCertificado,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerDependientesRequest
            {
                NumeroCertificado = numeroCertificado
            };

            var response = await _cliente.ObtenerDependientesAsync(request, cancellationToken: cancellationToken);

            if (!response.Exito)
            {
                _loggerEventGrid.Warning(
                    "Error al obtener dependientes desde gRPC",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado },
                        { CLAVE_LOG_MENSAJE, response.Mensaje }
                    });
                return new List<DependienteExternoDto>();
            }

            return response.Dependientes.Select(d => new DependienteExternoDto
            {
                Dependent_id = d.DependentId,
                Identification = d.Identification,
                Identification_type = d.IdentificationType,
                Names = d.Names,
                Surnames = d.Surnames,
                Birthdate = string.IsNullOrEmpty(d.Birthdate) ? null : d.Birthdate,
                Relationship = d.Relationship,
                Gender = d.Gender,
                Age = d.Age
            }).ToList();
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
            return new List<DependienteExternoDto>();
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
            return new List<DependienteExternoDto>();
        }
    }

    /// <inheritdoc />
    public async Task<PagosInstalmentosExternoDto?> ObtenerPagosInstalmentosAsync(
        string idContrato,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerPagosInstalmentosRequest
            {
                IdContrato = idContrato
            };

            var response = await _cliente.ObtenerPagosInstalmentosAsync(request, cancellationToken: cancellationToken);

            if (!response.Exito || response.Pagos == null)
            {
                _loggerEventGrid.Warning(
                    "Error al obtener pagos desde gRPC",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_ID_CONTRATO, idContrato },
                        { CLAVE_LOG_MENSAJE, response.Mensaje }
                    });
                return null;
            }

            return new PagosInstalmentosExternoDto
            {
                Total = (decimal)response.Pagos.Total,
                TotalPaid = (decimal)response.Pagos.TotalPaid,
                TotalCreditNote = (decimal)response.Pagos.TotalCreditNote,
                Installments = response.Pagos.Installments.Select(i => new InstalmentoExternoDto
                {
                    PaymentInstallmentId = i.PaymentInstallmentId,
                    ContractId = i.ContractId,
                    PaymentInstallmentNumber = i.PaymentInstallmentNumber,
                    DateToPay = string.IsNullOrEmpty(i.DateToPay) ? null : i.DateToPay,
                    CreatedDate = string.IsNullOrEmpty(i.CreatedDate) ? null : i.CreatedDate,
                    DatePaid = string.IsNullOrEmpty(i.DatePaid) ? null : i.DatePaid,
                    InstallmentAmount = (decimal)i.InstallmentAmount,
                    InstallmentStatusName = i.InstallmentStatusName
                }).ToList()
            };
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
            return null;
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
            return null;
        }
    }
}
