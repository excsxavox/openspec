using Grpc.Core;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Api.Grpc;

/// <summary>
/// Implementación del servicio gRPC de Conexión Externa
/// </summary>
public class ConexionExternaServicioGrpc : ConexionExternaGrpc.ConexionExternaGrpcBase
{
    private const string CLAVE_LOG_NUMERO_CERTIFICADO = "NumeroCertificado";
    private const string CLAVE_LOG_ID_CONTRATO = "IdContrato";

    private readonly IObtenerDependientesAffinityCasoDeUso _obtenerDependientesCasoDeUso;
    private readonly IObtenerPagosInstalmentosAffinityCasoDeUso _obtenerPagosInstalmentosCasoDeUso;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el servicio gRPC con los casos de uso necesarios
    /// </summary>
    public ConexionExternaServicioGrpc(
        IObtenerDependientesAffinityCasoDeUso obtenerDependientesCasoDeUso,
        IObtenerPagosInstalmentosAffinityCasoDeUso obtenerPagosInstalmentosCasoDeUso,
        ILoggerPort logger)
    {
        _obtenerDependientesCasoDeUso = obtenerDependientesCasoDeUso ??
            throw new ArgumentNullException(nameof(obtenerDependientesCasoDeUso));
        _obtenerPagosInstalmentosCasoDeUso = obtenerPagosInstalmentosCasoDeUso ??
            throw new ArgumentNullException(nameof(obtenerPagosInstalmentosCasoDeUso));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Obtiene los dependientes de un contrato desde Affinity API
    /// </summary>
    public override async Task<ObtenerDependientesResponse> ObtenerDependientes(
        ObtenerDependientesRequest request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.NumeroCertificado))
            {
                return new ObtenerDependientesResponse
                {
                    Exito = false,
                    Mensaje = "El número de certificado es requerido"
                };
            }

            var dependientes = await _obtenerDependientesCasoDeUso.EjecutarAsync(
                request.NumeroCertificado,
                context.CancellationToken);

            var response = new ObtenerDependientesResponse
            {
                Exito = true,
                Mensaje = "Dependientes obtenidos exitosamente"
            };

            response.Dependientes.AddRange(dependientes.Select(d => new DependienteDto
            {
                DependentId = d.Dependent_id,
                Identification = d.Identification,
                IdentificationType = d.Identification_type,
                Names = d.Names,
                Surnames = d.Surnames,
                Birthdate = d.Birthdate ?? string.Empty,
                Relationship = d.Relationship,
                Gender = d.Gender,
                Age = d.Age
            }));

            return response;
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error en gRPC ObtenerDependientes",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_NUMERO_CERTIFICADO, request.NumeroCertificado }
                });
            throw new RpcException(new Status(StatusCode.Internal, $"Error al obtener dependientes: {ex.Message}"));
        }
    }

    /// <summary>
    /// Obtiene los pagos e instalmentos de un contrato desde Affinity API
    /// </summary>
    public override async Task<ObtenerPagosInstalmentosResponse> ObtenerPagosInstalmentos(
        ObtenerPagosInstalmentosRequest request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.IdContrato))
            {
                return new ObtenerPagosInstalmentosResponse
                {
                    Exito = false,
                    Mensaje = "El ID de contrato es requerido"
                };
            }

            var pagos = await _obtenerPagosInstalmentosCasoDeUso.EjecutarAsync(
                request.IdContrato,
                context.CancellationToken);

            if (pagos == null)
            {
                return new ObtenerPagosInstalmentosResponse
                {
                    Exito = false,
                    Mensaje = "No se encontraron pagos para el contrato"
                };
            }

            var response = new ObtenerPagosInstalmentosResponse
            {
                Exito = true,
                Mensaje = "Pagos obtenidos exitosamente",
                Pagos = new PagosInstalmentosDto
                {
                    Total = (double)pagos.Total,
                    TotalPaid = (double)pagos.TotalPaid,
                    TotalCreditNote = (double)pagos.TotalCreditNote
                }
            };

            response.Pagos.Installments.AddRange(pagos.Installments.Select(i => new InstalmentoDto
            {
                PaymentInstallmentId = i.PaymentInstallmentId,
                ContractId = i.ContractId,
                PaymentInstallmentNumber = i.PaymentInstallmentNumber,
                DateToPay = i.DateToPay ?? string.Empty,
                CreatedDate = i.CreatedDate ?? string.Empty,
                DatePaid = i.DatePaid ?? string.Empty,
                InstallmentAmount = (double)i.InstallmentAmount,
                InstallmentStatusName = i.InstallmentStatusName
            }));

            return response;
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error en gRPC ObtenerPagosInstalmentos",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_CONTRATO, request.IdContrato }
                });
            throw new RpcException(new Status(StatusCode.Internal, $"Error al obtener pagos: {ex.Message}"));
        }
    }
}
