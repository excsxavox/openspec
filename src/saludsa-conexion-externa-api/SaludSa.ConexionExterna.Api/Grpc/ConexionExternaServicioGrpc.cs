using System.Text.Json;
using Grpc.Core;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;
// No importar el namespace SaludSa.Compartido.Grpc.ConexionExterna para evitar conflictos
// El compilador usará automáticamente los tipos generados localmente (servidor) cuando se compila el .proto con GrpcServices="Server"
// Los tipos generados localmente tienen el mismo namespace pero están en el ensamblado local

namespace SaludSa.ConexionExterna.Api.Grpc;

/// <summary>
/// Implementación del servicio gRPC de Conexión Externa
/// Nota: Usa los tipos generados localmente (servidor) para evitar conflictos con los tipos del cliente en SaludSa.Compartido.
/// El compilador resuelve automáticamente el conflicto usando el tipo local cuando hay ambigüedad.
/// Se suprime la advertencia CS0436 porque el comportamiento es correcto (usa el tipo local).
/// </summary>
#pragma warning disable CS0436 // El tipo en conflicto se resuelve usando el generado localmente (comportamiento correcto)
public class ConexionExternaServicioGrpc : SaludSa.Compartido.Grpc.ConexionExterna.ConexionExternaGrpc.ConexionExternaGrpcBase
{
    private const string CLAVE_LOG_NUMERO_CERTIFICADO = "NumeroCertificado";
    private const string CLAVE_LOG_ID_CONTRATO = "IdContrato";
    private const string CLAVE_LOG_ID_COMPANIA = "IdCompania";
    private const string CLAVE_LOG_IDENTIFICACION = "Identificacion";

    private const string CLAVE_LOG_CLIENT_ID = "ClientId";

    private readonly IObtenerDependientesAffinityCasoDeUso _obtenerDependientesCasoDeUso;
    private readonly IObtenerPagosInstalmentosAffinityCasoDeUso _obtenerPagosInstalmentosCasoDeUso;
    private readonly IObtenerProductosRequerimientoAffinityCasoDeUso _obtenerProductosRequerimientoCasoDeUso;
    private readonly IGenerarRequerimientoAffinityCasoDeUso _generarRequerimientoCasoDeUso;
    private readonly IObtenerCancelacionesCustomerSupportCasoDeUso _obtenerCancelacionesCustomerSupportCasoDeUso;
    private readonly IObtenerNombreArchivoDigitalizacionCasoDeUso _obtenerNombreArchivoDigitalizacionCasoDeUso;
    private readonly IObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso _obtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso;
    private readonly ILoggerPort _logger;

    private static readonly JsonSerializerOptions OpcionesJsonDigitalizacion = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Inicializa el servicio gRPC con los casos de uso necesarios
    /// </summary>
    public ConexionExternaServicioGrpc(
        IObtenerDependientesAffinityCasoDeUso obtenerDependientesCasoDeUso,
        IObtenerPagosInstalmentosAffinityCasoDeUso obtenerPagosInstalmentosCasoDeUso,
        IObtenerProductosRequerimientoAffinityCasoDeUso obtenerProductosRequerimientoCasoDeUso,
        IGenerarRequerimientoAffinityCasoDeUso generarRequerimientoCasoDeUso,
        IObtenerCancelacionesCustomerSupportCasoDeUso obtenerCancelacionesCustomerSupportCasoDeUso,
        IObtenerNombreArchivoDigitalizacionCasoDeUso obtenerNombreArchivoDigitalizacionCasoDeUso,
        IObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso obtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso,
        ILoggerPort logger)
    {
        _obtenerDependientesCasoDeUso = obtenerDependientesCasoDeUso ??
            throw new ArgumentNullException(nameof(obtenerDependientesCasoDeUso));
        _obtenerPagosInstalmentosCasoDeUso = obtenerPagosInstalmentosCasoDeUso ??
            throw new ArgumentNullException(nameof(obtenerPagosInstalmentosCasoDeUso));
        _obtenerProductosRequerimientoCasoDeUso = obtenerProductosRequerimientoCasoDeUso ??
            throw new ArgumentNullException(nameof(obtenerProductosRequerimientoCasoDeUso));
        _generarRequerimientoCasoDeUso = generarRequerimientoCasoDeUso ??
            throw new ArgumentNullException(nameof(generarRequerimientoCasoDeUso));
        _obtenerCancelacionesCustomerSupportCasoDeUso = obtenerCancelacionesCustomerSupportCasoDeUso ??
            throw new ArgumentNullException(nameof(obtenerCancelacionesCustomerSupportCasoDeUso));
        _obtenerNombreArchivoDigitalizacionCasoDeUso = obtenerNombreArchivoDigitalizacionCasoDeUso ??
            throw new ArgumentNullException(nameof(obtenerNombreArchivoDigitalizacionCasoDeUso));
        _obtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso = obtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso ??
            throw new ArgumentNullException(nameof(obtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Obtiene los dependientes de un contrato desde Affinity API
    /// </summary>
    public override async Task<SaludSa.Compartido.Grpc.ConexionExterna.ObtenerDependientesResponse> ObtenerDependientes(
        SaludSa.Compartido.Grpc.ConexionExterna.ObtenerDependientesRequest request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.NumeroCertificado))
            {
                return new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerDependientesResponse
                {
                    Exito = false,
                    Mensaje = "El número de certificado es requerido"
                };
            }

            var dependientes = await _obtenerDependientesCasoDeUso.EjecutarAsync(
                request.NumeroCertificado,
                context.CancellationToken);

            var response = new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerDependientesResponse
            {
                Exito = true,
                Mensaje = "Dependientes obtenidos exitosamente"
            };

            response.Dependientes.AddRange(dependientes.Select(d => new SaludSa.Compartido.Grpc.ConexionExterna.DependienteDto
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
    public override async Task<SaludSa.Compartido.Grpc.ConexionExterna.ObtenerPagosInstalmentosResponse> ObtenerPagosInstalmentos(
        SaludSa.Compartido.Grpc.ConexionExterna.ObtenerPagosInstalmentosRequest request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.IdContrato))
            {
                return new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerPagosInstalmentosResponse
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
                return new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerPagosInstalmentosResponse
                {
                    Exito = false,
                    Mensaje = "No se encontraron pagos para el contrato"
                };
            }

            var response = new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerPagosInstalmentosResponse
            {
                Exito = true,
                Mensaje = "Pagos obtenidos exitosamente",
                Pagos = new SaludSa.Compartido.Grpc.ConexionExterna.PagosInstalmentosDto
                {
                    Total = (double)pagos.Total,
                    TotalPaid = (double)pagos.TotalPaid,
                    TotalCreditNote = (double)pagos.TotalCreditNote
                }
            };

            response.Pagos.Installments.AddRange(pagos.Installments.Select(i => new SaludSa.Compartido.Grpc.ConexionExterna.InstalmentoDto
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

    /// <summary>
    /// Obtiene los productos de requerimiento desde Affinity API
    /// </summary>
    public override async Task<SaludSa.Compartido.Grpc.ConexionExterna.ObtenerProductosRequerimientoResponse> ObtenerProductosRequerimiento(
        SaludSa.Compartido.Grpc.ConexionExterna.ObtenerProductosRequerimientoRequest request,
        ServerCallContext context)
    {
        _logger.Info(
            "gRPC Handler: ObtenerProductosRequerimiento recibido",
            new Dictionary<string, string>
            {
                { CLAVE_LOG_ID_COMPANIA, request.IdCompania },
                { CLAVE_LOG_IDENTIFICACION, request.Identificacion }
            });

        try
        {
            var resultadoUseCase = await _obtenerProductosRequerimientoCasoDeUso.EjecutarAsync(
                (request.IdCompania, request.Identificacion),
                context.CancellationToken);
            return MapearRespuestaProductosRequerimientoServidor(resultadoUseCase);
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error en gRPC ObtenerProductosRequerimiento",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_COMPANIA, request.IdCompania },
                    { CLAVE_LOG_IDENTIFICACION, request.Identificacion }
                });
            throw new RpcException(new Status(StatusCode.Internal, $"Error al obtener productos: {ex.Message}"));
        }
    }

    /// <summary>
    /// Genera un requerimiento en Affinity API
    /// </summary>
    public override async Task<SaludSa.Compartido.Grpc.ConexionExterna.GenerarRequerimientoResponse> GenerarRequerimiento(
        SaludSa.Compartido.Grpc.ConexionExterna.GenerarRequerimientoRequest request,
        ServerCallContext context)
    {
        try
        {
            // Validar todos los campos usando el helper
            var erroresValidacion = GenerarRequerimientoValidacionHelper.ValidarTodo(
                request,
                out var companyId,
                out var clientId,
                out var typeRequirementId,
                out var requesterTypeId,
                out var contractId);

            if (erroresValidacion.Count > 0)
            {
                // Retornar primer error o combinar todos los errores
                var mensajeError = erroresValidacion.Count == 1
                    ? erroresValidacion[0]
                    : $"Errores de validación: {string.Join("; ", erroresValidacion)}";

                return new SaludSa.Compartido.Grpc.ConexionExterna.GenerarRequerimientoResponse
                {
                    Exito = false,
                    Mensaje = mensajeError
                };
            }

            // Map gRPC request (strings) to Core DTO (with converted ints)
            var solicitud = new GenerarRequerimientoAffinityRequest
            {
                CompanyId = companyId,
                Identification = request.Identificacion,
                ClientId = clientId,
                TypeRequirementId = typeRequirementId,
                RequesterTypeId = requesterTypeId,
                ContractId = contractId,
                RelationshipRequester = request.RelationshipRequester,
                RequesterName = request.RequesterName,
                ContactPhone = request.ContactPhone,
                Observation = request.Observation ?? string.Empty
            };

            // Call use case
            var requerimiento = await _generarRequerimientoCasoDeUso.EjecutarAsync(
                solicitud,
                context.CancellationToken);

            if (requerimiento == null)
            {
                return new SaludSa.Compartido.Grpc.ConexionExterna.GenerarRequerimientoResponse
                {
                    Exito = false,
                    Mensaje = "No se pudo generar el requerimiento"
                };
            }

            // Build response
            var response = new SaludSa.Compartido.Grpc.ConexionExterna.GenerarRequerimientoResponse
            {
                Exito = true,
                Mensaje = "Requerimiento generado exitosamente",
                Requerimiento = new SaludSa.Compartido.Grpc.ConexionExterna.GenerarRequerimientoDto
                {
                    RequirementFlowEventId = requerimiento.RequirementFlowEventId
                }
            };

            return response;
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error en gRPC GenerarRequerimiento",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_COMPANIA, request.CompanyId },
                    { CLAVE_LOG_IDENTIFICACION, request.Identificacion }
                });
            throw new RpcException(new Status(StatusCode.Internal, $"Error al generar requerimiento: {ex.Message}"));
        }
    }

    /// <summary>
    /// Obtiene las cancelaciones de un cliente desde CustomerSupport API
    /// </summary>
    public override async Task<SaludSa.Compartido.Grpc.ConexionExterna.ObtenerCancelacionesCustomerSupportResponse> ObtenerCancelacionesCustomerSupport(
        SaludSa.Compartido.Grpc.ConexionExterna.ObtenerCancelacionesCustomerSupportRequest request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.ClientId))
            {
                return new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerCancelacionesCustomerSupportResponse
                {
                    Exito = false,
                    Mensaje = "El client_id es requerido"
                };
            }

            var cancelaciones = await _obtenerCancelacionesCustomerSupportCasoDeUso.EjecutarAsync(
                request.ClientId,
                context.CancellationToken);

            var response = new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerCancelacionesCustomerSupportResponse
            {
                Exito = true,
                Mensaje = "Cancelaciones obtenidas exitosamente"
            };

            response.Cancelaciones.AddRange(cancelaciones.Select(c => new SaludSa.Compartido.Grpc.ConexionExterna.CancelacionCustomerSupportDto
            {
                Title = c.Title,
                CompanyId = c.CompanyId,
                PlanId = c.PlanId,
                CompanyName = c.CompanyName,
                PlanName = c.PlanName,
                EventDate = c.EventDate,
                Reason = c.Reason,
                User = c.User
            }));

            return response;
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error en gRPC ObtenerCancelacionesCustomerSupport",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, request.ClientId }
                });
            throw new RpcException(new Status(StatusCode.Internal, $"Error al obtener cancelaciones: {ex.Message}"));
        }
    }

    /// <summary>
    /// Obtiene los servicios de asistencia por cliente y compañía desde CustomerSupport API (getAssistanceServicesByClientCompany)
    /// </summary>
    public override async Task<SaludSa.Compartido.Grpc.ConexionExterna.ObtenerServiciosAsistenciaPorClienteCompaniaResponse> ObtenerServiciosAsistenciaPorClienteCompania(
        SaludSa.Compartido.Grpc.ConexionExterna.ObtenerServiciosAsistenciaPorClienteCompaniaRequest request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.ClientIdentification) || string.IsNullOrWhiteSpace(request.AssistanceCompanyId))
            {
                return new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerServiciosAsistenciaPorClienteCompaniaResponse
                {
                    Exito = false,
                    Mensaje = "client_identification y assistance_company_id son requeridos",
                    Contenido = string.Empty
                };
            }

            var resultado = await _obtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso.EjecutarAsync(
                (request.ClientIdentification, request.AssistanceCompanyId),
                context.CancellationToken);

            return new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerServiciosAsistenciaPorClienteCompaniaResponse
            {
                Exito = resultado.Exito,
                Mensaje = resultado.Mensaje,
                Contenido = resultado.Contenido ?? string.Empty
            };
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error en gRPC ObtenerServiciosAsistenciaPorClienteCompania",
                ex,
                new Dictionary<string, string>
                {
                    { "ClientIdentification", request.ClientIdentification },
                    { "AssistanceCompanyId", request.AssistanceCompanyId }
                });
            throw new RpcException(new Status(StatusCode.Internal, $"Error al obtener servicios de asistencia: {ex.Message}"));
        }
    }

    /// <summary>
    /// Obtiene solo el nombre del archivo de digitalización para el contract_id indicado (API getFileName).
    /// </summary>
    public override async Task<SaludSa.Compartido.Grpc.ConexionExterna.ObtenerNombreArchivoDigitalizacionResponse> ObtenerNombreArchivoDigitalizacion(
        SaludSa.Compartido.Grpc.ConexionExterna.ObtenerNombreArchivoDigitalizacionRequest request,
        ServerCallContext context)
    {
        try
        {
            var resultado = await _obtenerNombreArchivoDigitalizacionCasoDeUso.EjecutarAsync(
                request.ContractId,
                context.CancellationToken);

            var nombreArchivo = ExtraerNombreArchivoDeRespuesta(resultado);

            if (nombreArchivo != null)
            {
                return new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerNombreArchivoDigitalizacionResponse
                {
                    Exito = true,
                    Mensaje = "Nombre de archivo obtenido correctamente",
                    NombreArchivo = nombreArchivo
                };
            }

            var mensajeError = ObtenerMensajeErrorDeRespuesta(resultado);
            return new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerNombreArchivoDigitalizacionResponse
            {
                Exito = false,
                Mensaje = mensajeError,
                NombreArchivo = string.Empty
            };
        }
        catch (Exception ex)
        {
            _logger.Error("Error en gRPC ObtenerNombreArchivoDigitalizacion", ex);
            throw new RpcException(new Status(StatusCode.Internal, $"Error al obtener nombre de archivo: {ex.Message}"));
        }
    }

    private static string? ExtraerNombreArchivoDeRespuesta(ResultadoObtenerNombreArchivoDigitalizacion resultado)
    {
        if (resultado.Contenido == null || resultado.Contenido.Length == 0)
        {
            return null;
        }

        var tipoContenido = resultado.TipoContenido ?? string.Empty;
        var contenidoStr = System.Text.Encoding.UTF8.GetString(resultado.Contenido);

        if (tipoContenido.Contains("application/json", StringComparison.OrdinalIgnoreCase))
        {
            var wrapper = JsonSerializer.Deserialize<RespuestaGetFileNameDigitalizacion>(
                contenidoStr,
                OpcionesJsonDigitalizacion);
            if (wrapper != null && wrapper.Status && wrapper.Data != null)
            {
                return wrapper.Data.FileName ?? string.Empty;
            }

            return null;
        }

        return string.IsNullOrWhiteSpace(contenidoStr) ? null : contenidoStr.Trim();
    }

    private static string ObtenerMensajeErrorDeRespuesta(ResultadoObtenerNombreArchivoDigitalizacion resultado)
    {
        if (resultado.Contenido == null || resultado.Contenido.Length == 0)
        {
            return "No se recibió respuesta del servicio de digitalización.";
        }

        var tipoContenido = resultado.TipoContenido ?? string.Empty;
        var contenidoStr = System.Text.Encoding.UTF8.GetString(resultado.Contenido);

        if (tipoContenido.Contains("application/json", StringComparison.OrdinalIgnoreCase))
        {
            var wrapper = JsonSerializer.Deserialize<RespuestaGetFileNameDigitalizacion>(
                contenidoStr,
                OpcionesJsonDigitalizacion);
            if (wrapper?.Error != null)
            {
                return wrapper.Error.Message ?? wrapper.Message ?? "Error en el servicio de digitalización.";
            }

            return wrapper?.Message ?? "Error en el servicio de digitalización.";
        }

        return "Error en el servicio de digitalización.";
    }

    /// <summary>
    /// Mapea el resultado del caso de uso (Core) a la respuesta gRPC del servidor.
    /// </summary>
    private static SaludSa.Compartido.Grpc.ConexionExterna.ObtenerProductosRequerimientoResponse MapearRespuestaProductosRequerimientoServidor(
        ObtenerProductosRequerimientoResultado resultado)
    {
        var response = new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerProductosRequerimientoResponse
        {
            Exito = resultado.Exito,
            Mensaje = resultado.Mensaje
        };
        foreach (var p in resultado.Productos)
        {
            response.Productos.Add(new SaludSa.Compartido.Grpc.ConexionExterna.ProductoRequerimientoDto
            {
                Plan = p.Plan,
                ClientId = p.ClientId,
                StartDate = p.StartDate,
                EndDate = p.EndDate,
                ContractId = p.ContractId,
                CertificateNumber = p.CertificateNumber
            });
        }
        return response;
    }
#pragma warning restore CS0436
}
