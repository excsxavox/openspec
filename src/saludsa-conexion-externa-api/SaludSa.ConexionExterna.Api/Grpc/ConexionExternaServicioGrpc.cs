using System.Text.Json;
using Grpc.Core;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Puertos;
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
    private const string MENSAJE_CLIENT_ID_REQUERIDO = "El client_id es requerido";

    private readonly IObtenerDependientesAffinityCasoDeUso _obtenerDependientesCasoDeUso;
    private readonly IObtenerPagosInstalmentosAffinityCasoDeUso _obtenerPagosInstalmentosCasoDeUso;
    private readonly IObtenerProductosRequerimientoAffinityCasoDeUso _obtenerProductosRequerimientoCasoDeUso;
    private readonly IGenerarRequerimientoAffinityCasoDeUso _generarRequerimientoCasoDeUso;
    private readonly IObtenerCancelacionesCustomerSupportCasoDeUso _obtenerCancelacionesCustomerSupportCasoDeUso;
    private readonly IObtenerIncidentesCustomerSupportCasoDeUso _obtenerIncidentesCustomerSupportCasoDeUso;
    private readonly IObtenerControlCalidadCustomerSupportCasoDeUso _obtenerControlCalidadCustomerSupportCasoDeUso;
    private readonly IObtenerCitasCustomerSupportCasoDeUso _obtenerCitasCustomerSupportCasoDeUso;
    private readonly IObtenerCustomerServiceCustomerSupportCasoDeUso _obtenerCustomerServiceCustomerSupportCasoDeUso;
    private readonly IObtenerWelcomeCampaignCustomerSupportCasoDeUso _obtenerWelcomeCampaignCustomerSupportCasoDeUso;
    private readonly IObtenerNombreArchivoDigitalizacionCasoDeUso _obtenerNombreArchivoDigitalizacionCasoDeUso;
    private readonly IObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso _obtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso;
    private readonly ICrearSolicitudAsistenciaCustomerSupportCasoDeUso _crearSolicitudAsistenciaCustomerSupportCasoDeUso;
    private readonly IObtenerComplaintCustomerSupportCasoDeUso _obtenerComplaintCustomerSupportCasoDeUso;
    private readonly ICalcularIncentivoPorReglaCasoDeUso _calcularIncentivoPorReglaCasoDeUso;
    private readonly ILoggerPort _logger;

    private static readonly JsonSerializerOptions OpcionesJsonDigitalizacion = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Inicializa el servicio gRPC con los casos de uso necesarios
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "S107:Methods should not have too many parameters", Justification = "Dependencias del servicio gRPC; agrupar requeriría refactor mayor.")]
    public ConexionExternaServicioGrpc(
        IObtenerDependientesAffinityCasoDeUso obtenerDependientesCasoDeUso,
        IObtenerPagosInstalmentosAffinityCasoDeUso obtenerPagosInstalmentosCasoDeUso,
        IObtenerProductosRequerimientoAffinityCasoDeUso obtenerProductosRequerimientoCasoDeUso,
        IGenerarRequerimientoAffinityCasoDeUso generarRequerimientoCasoDeUso,
        IObtenerCancelacionesCustomerSupportCasoDeUso obtenerCancelacionesCustomerSupportCasoDeUso,
        IObtenerIncidentesCustomerSupportCasoDeUso obtenerIncidentesCustomerSupportCasoDeUso,
        IObtenerControlCalidadCustomerSupportCasoDeUso obtenerControlCalidadCustomerSupportCasoDeUso,
        IObtenerCitasCustomerSupportCasoDeUso obtenerCitasCustomerSupportCasoDeUso,
        IObtenerCustomerServiceCustomerSupportCasoDeUso obtenerCustomerServiceCustomerSupportCasoDeUso,
        IObtenerWelcomeCampaignCustomerSupportCasoDeUso obtenerWelcomeCampaignCustomerSupportCasoDeUso,
        IObtenerNombreArchivoDigitalizacionCasoDeUso obtenerNombreArchivoDigitalizacionCasoDeUso,
        IObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso obtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso,
        ICrearSolicitudAsistenciaCustomerSupportCasoDeUso crearSolicitudAsistenciaCustomerSupportCasoDeUso,
        IObtenerComplaintCustomerSupportCasoDeUso obtenerComplaintCustomerSupportCasoDeUso,
        ICalcularIncentivoPorReglaCasoDeUso calcularIncentivoPorReglaCasoDeUso,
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
        _obtenerIncidentesCustomerSupportCasoDeUso = obtenerIncidentesCustomerSupportCasoDeUso ??
            throw new ArgumentNullException(nameof(obtenerIncidentesCustomerSupportCasoDeUso));
        _obtenerControlCalidadCustomerSupportCasoDeUso = obtenerControlCalidadCustomerSupportCasoDeUso ??
            throw new ArgumentNullException(nameof(obtenerControlCalidadCustomerSupportCasoDeUso));
        _obtenerCitasCustomerSupportCasoDeUso = obtenerCitasCustomerSupportCasoDeUso ??
            throw new ArgumentNullException(nameof(obtenerCitasCustomerSupportCasoDeUso));
        _obtenerCustomerServiceCustomerSupportCasoDeUso = obtenerCustomerServiceCustomerSupportCasoDeUso ??
            throw new ArgumentNullException(nameof(obtenerCustomerServiceCustomerSupportCasoDeUso));
        _obtenerWelcomeCampaignCustomerSupportCasoDeUso = obtenerWelcomeCampaignCustomerSupportCasoDeUso ??
            throw new ArgumentNullException(nameof(obtenerWelcomeCampaignCustomerSupportCasoDeUso));
        _obtenerNombreArchivoDigitalizacionCasoDeUso = obtenerNombreArchivoDigitalizacionCasoDeUso ??
            throw new ArgumentNullException(nameof(obtenerNombreArchivoDigitalizacionCasoDeUso));
        _obtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso = obtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso ??
            throw new ArgumentNullException(nameof(obtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso));
        _crearSolicitudAsistenciaCustomerSupportCasoDeUso = crearSolicitudAsistenciaCustomerSupportCasoDeUso ??
            throw new ArgumentNullException(nameof(crearSolicitudAsistenciaCustomerSupportCasoDeUso));
        _obtenerComplaintCustomerSupportCasoDeUso = obtenerComplaintCustomerSupportCasoDeUso ??
            throw new ArgumentNullException(nameof(obtenerComplaintCustomerSupportCasoDeUso));
        _calcularIncentivoPorReglaCasoDeUso = calcularIncentivoPorReglaCasoDeUso ??
            throw new ArgumentNullException(nameof(calcularIncentivoPorReglaCasoDeUso));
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
            List<SaludSa.ConexionExterna.Core.Aplicacion.Contratos.DependienteAffinityDto> dependientes;
            if (request.ClientId > 0)
            {
                dependientes = await _obtenerDependientesCasoDeUso.EjecutarPorClienteAsync(
                    request.ClientId,
                    context.CancellationToken);
            }
            else if (request.ContractId > 0)
            {
                dependientes = await _obtenerDependientesCasoDeUso.EjecutarPorContratoAsync(
                    request.ContractId,
                    context.CancellationToken);
            }
            else if (!string.IsNullOrWhiteSpace(request.NumeroCertificado))
            {
                dependientes = await _obtenerDependientesCasoDeUso.EjecutarAsync(
                    request.NumeroCertificado,
                    context.CancellationToken);
            }
            else
            {
                return new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerDependientesResponse
                {
                    Exito = false,
                    Mensaje = "Se requiere client_id, número de certificado o contract_id"
                };
            }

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
            _logger.Error("Error en gRPC ObtenerDependientes", ex);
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
            _logger.Error("Error en gRPC ObtenerPagosInstalmentos", ex);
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
        try
        {
            var resultadoUseCase = await _obtenerProductosRequerimientoCasoDeUso.EjecutarAsync(
                (request.IdCompania, request.Identificacion),
                context.CancellationToken);
            return MapearRespuestaProductosRequerimientoServidor(resultadoUseCase);
        }
        catch (Exception ex)
        {
            _logger.Error("Error en gRPC ObtenerProductosRequerimiento", ex);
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
            _logger.Error("Error en gRPC GenerarRequerimiento", ex);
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
                    Mensaje = MENSAJE_CLIENT_ID_REQUERIDO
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
            _logger.Error("Error en gRPC ObtenerCancelacionesCustomerSupport", ex);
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
            _logger.Error("Error en gRPC ObtenerServiciosAsistenciaPorClienteCompania", ex);
            throw new RpcException(new Status(StatusCode.Internal, $"Error al obtener servicios de asistencia: {ex.Message}"));
        }
    }

    /// <summary>
    /// Crea una solicitud de asistencia en CustomerSupport API (POST api/CustomerSupport/assistanceRequest)
    /// </summary>
    public override async Task<SaludSa.Compartido.Grpc.ConexionExterna.CrearSolicitudAsistenciaCustomerSupportResponse> CrearSolicitudAsistenciaCustomerSupport(
        SaludSa.Compartido.Grpc.ConexionExterna.CrearSolicitudAsistenciaCustomerSupportRequest request,
        ServerCallContext context)
    {
        try
        {
            if (request.ContractId <= 0 || request.RequestTypeId <= 0 || request.UserId <= 0)
            {
                return new SaludSa.Compartido.Grpc.ConexionExterna.CrearSolicitudAsistenciaCustomerSupportResponse
                {
                    Exito = false,
                    Mensaje = "contract_id, request_type_id y user_id son requeridos y deben ser mayores a 0",
                    Contenido = string.Empty
                };
            }

            var resultado = await _crearSolicitudAsistenciaCustomerSupportCasoDeUso.EjecutarAsync(
                (request.ContractId, request.RequestTypeId, request.UserId),
                context.CancellationToken);

            return new SaludSa.Compartido.Grpc.ConexionExterna.CrearSolicitudAsistenciaCustomerSupportResponse
            {
                Exito = resultado.Exito,
                Mensaje = resultado.Mensaje,
                Contenido = resultado.Contenido ?? string.Empty
            };
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error en gRPC CrearSolicitudAsistenciaCustomerSupport",
                ex,
                new Dictionary<string, string>
                {
                    { "ContractId", request.ContractId.ToString() },
                    { "RequestTypeId", request.RequestTypeId.ToString() },
                    { "UserId", request.UserId.ToString() }
                });
            throw new RpcException(new Status(StatusCode.Internal, $"Error al crear solicitud de asistencia: {ex.Message}"));
        }
    }

    /// <summary>
    /// Obtiene complaint desde CustomerSupport API (api/CustomerSupport/complaint/{id})
    /// </summary>
    public override async Task<SaludSa.Compartido.Grpc.ConexionExterna.ObtenerComplaintCustomerSupportResponse> ObtenerComplaintCustomerSupport(
        SaludSa.Compartido.Grpc.ConexionExterna.ObtenerComplaintCustomerSupportRequest request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Id))
            {
                return new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerComplaintCustomerSupportResponse
                {
                    Exito = false,
                    Mensaje = "El id es requerido",
                    Contenido = string.Empty
                };
            }

            var resultado = await _obtenerComplaintCustomerSupportCasoDeUso.EjecutarAsync(
                request.Id,
                context.CancellationToken);

            return new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerComplaintCustomerSupportResponse
            {
                Exito = resultado.Exito,
                Mensaje = resultado.Mensaje ?? string.Empty,
                Contenido = resultado.Contenido ?? string.Empty
            };
        }
        catch (Exception ex)
        {
            _logger.Error("Error en gRPC ObtenerComplaintCustomerSupport", ex);
            throw new RpcException(new Status(StatusCode.Internal, $"Error al obtener complaint: {ex.Message}"));
        }
    }

    /// <summary>
    /// Obtiene los incidentes de un cliente desde CustomerSupport API
    /// </summary>
    public override async Task<SaludSa.Compartido.Grpc.ConexionExterna.ObtenerIncidentesCustomerSupportResponse> ObtenerIncidentesCustomerSupport(
        SaludSa.Compartido.Grpc.ConexionExterna.ObtenerIncidentesCustomerSupportRequest request,
        ServerCallContext context)
    {
        try
        {
            var incidentes = await _obtenerIncidentesCustomerSupportCasoDeUso.EjecutarAsync(
                request.ClientId,
                context.CancellationToken);

            var response = new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerIncidentesCustomerSupportResponse
            {
                Exito = true,
                Mensaje = "Incidentes obtenidos exitosamente"
            };

            if (incidentes != null)
            {
                response.Incidentes.AddRange(incidentes.Select(i => new SaludSa.Compartido.Grpc.ConexionExterna.IncidenteCustomerSupportDto
                {
                    Title = i.Title ?? string.Empty,
                    Status = i.Status ?? string.Empty,
                    NotificationDate = i.NotificationDate ?? string.Empty,
                    IncidentDate = i.IncidentDate ?? string.Empty,
                    IncidentNumber = (int)i.IncidentNumber,
                    CompanyId = (int)i.CompanyId,
                    CompanyName = i.CompanyName ?? string.Empty,
                    PlanId = (int)i.PlanId,
                    PlanName = i.PlanName ?? string.Empty,
                    Observation = i.Observation ?? string.Empty,
                    OperatorName = i.Operator ?? string.Empty,
                    EntryDate = i.EntryDate ?? string.Empty
                }));
            }

            return response;
        }
        catch (ArgumentException ex)
        {
            return new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerIncidentesCustomerSupportResponse
            {
                Exito = false,
                Mensaje = ex.Message
            };
        }
        catch (Exception ex)
        {
            _logger.Error("Error en gRPC ObtenerIncidentesCustomerSupport", ex);
            throw new RpcException(new Status(StatusCode.Internal, $"Error al obtener incidentes: {ex.Message}"));
        }
    }

    /// <summary>
    /// Obtiene el control de calidad de un cliente desde CustomerSupport API
    /// </summary>
    public override async Task<SaludSa.Compartido.Grpc.ConexionExterna.ObtenerControlCalidadCustomerSupportResponse> ObtenerControlCalidadCustomerSupport(
        SaludSa.Compartido.Grpc.ConexionExterna.ObtenerControlCalidadCustomerSupportRequest request,
        ServerCallContext context)
    {
        try
        {
            var registros = await _obtenerControlCalidadCustomerSupportCasoDeUso.EjecutarAsync(
                request.ClientId,
                context.CancellationToken);

            var response = new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerControlCalidadCustomerSupportResponse
            {
                Exito = true,
                Mensaje = "Control de calidad obtenido exitosamente"
            };

            foreach (var r in registros)
            {
                response.Registros.Add(MapControlCalidadRegistroToGrpcDto(r));
            }

            return response;
        }
        catch (ArgumentException ex)
        {
            return new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerControlCalidadCustomerSupportResponse
            {
                Exito = false,
                Mensaje = ex.Message
            };
        }
        catch (Exception ex)
        {
            _logger.Error("Error en gRPC ObtenerControlCalidadCustomerSupport", ex);
            throw new RpcException(new Status(StatusCode.Internal, $"Error al obtener control de calidad: {ex.Message}"));
        }
    }

    /// <summary>
    /// Mapea un registro de control de calidad del contrato Core al DTO gRPC.
    /// </summary>
    /// <param name="r">Registro de control de calidad desde el caso de uso.</param>
    /// <returns>DTO gRPC listo para la respuesta.</returns>
    private static SaludSa.Compartido.Grpc.ConexionExterna.ControlCalidadCustomerSupportDto MapControlCalidadRegistroToGrpcDto(
        ControlCalidadCustomerSupportDto r)
    {
        var dto = new SaludSa.Compartido.Grpc.ConexionExterna.ControlCalidadCustomerSupportDto
        {
            Title = r.Title ?? string.Empty,
            CompanyId = (int)r.CompanyId,
            CompanyName = r.CompanyName ?? string.Empty,
            PlanId = (int)r.PlanId,
            PlanName = r.PlanName ?? string.Empty,
            OperatorName = r.Operator ?? string.Empty,
            EntryDate = r.EntryDate ?? string.Empty,
            Observation = r.Observation ?? string.Empty
        };
        if (r.Handlings != null)
        {
            dto.Handlings.AddRange(r.Handlings.Select(h => new SaludSa.Compartido.Grpc.ConexionExterna.ControlCalidadHandlingDto
            {
                HandlingDate = h.HandlingDate ?? string.Empty,
                OperatorName = h.Operator ?? string.Empty,
                Observation = h.Observation ?? string.Empty,
                Phone = h.Phone ?? string.Empty
            }));
        }
        if (r.Detail != null)
        {
            dto.Detail.AddRange(r.Detail.Select(d => new SaludSa.Compartido.Grpc.ConexionExterna.ControlCalidadDetailDto
            {
                CompanyId = (int)d.CompanyId,
                CompanyName = d.CompanyName ?? string.Empty,
                PlanId = (int)d.PlanId,
                PlanName = d.PlanName ?? string.Empty,
                AppointmentDate = d.AppointmentDate ?? string.Empty,
                Patient = d.Patient ?? string.Empty,
                Relationship = d.Relationship ?? string.Empty,
                SpecialtyType = d.SpecialtyType ?? string.Empty,
                Specialty = d.Specialty ?? string.Empty,
                Ciudad = d.Ciudad ?? string.Empty,
                Clinic = d.Clinic ?? string.Empty,
                Doctor = d.Doctor ?? string.Empty,
                Observation = d.Observation ?? string.Empty
            }));
        }
        if (r.Survey != null)
        {
            foreach (var s in r.Survey)
            {
                var surveyDto = new SaludSa.Compartido.Grpc.ConexionExterna.ControlCalidadSurveyDto
                {
                    Title = s.Title ?? string.Empty,
                    CompanyId = (int)s.CompanyId,
                    CompanyName = s.CompanyName ?? string.Empty,
                    PlanId = (int)s.PlanId,
                    PlanName = s.PlanName ?? string.Empty,
                    Identification = s.Identification ?? string.Empty,
                    FullName = s.FullName ?? string.Empty,
                    Phone = s.Phone ?? string.Empty,
                    SurveyDate = s.SurveyDate ?? string.Empty
                };
                if (s.Questions != null)
                {
                    surveyDto.Questions.AddRange(s.Questions.Select(q => new SaludSa.Compartido.Grpc.ConexionExterna.ControlCalidadQuestionDto
                    {
                        Question = q.Question ?? string.Empty,
                        Answer = q.Answer ?? string.Empty
                    }));
                }
                dto.Survey.Add(surveyDto);
            }
        }
        return dto;
    }

    /// <summary>
    /// Obtiene las citas de un cliente desde CustomerSupport API
    /// </summary>
    public override async Task<SaludSa.Compartido.Grpc.ConexionExterna.ObtenerCitasCustomerSupportResponse> ObtenerCitasCustomerSupport(
        SaludSa.Compartido.Grpc.ConexionExterna.ObtenerCitasCustomerSupportRequest request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.ClientId))
            {
                return new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerCitasCustomerSupportResponse
                {
                    Exito = false,
                    Mensaje = MENSAJE_CLIENT_ID_REQUERIDO
                };
            }

            var citas = await _obtenerCitasCustomerSupportCasoDeUso.EjecutarAsync(
                request.ClientId,
                context.CancellationToken);

            var response = new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerCitasCustomerSupportResponse
            {
                Exito = true,
                Mensaje = "Citas obtenidas exitosamente"
            };

            response.Citas.AddRange(citas.Select(c => new SaludSa.Compartido.Grpc.ConexionExterna.CitaCustomerSupportDto
            {
                Title = c.Title,
                PatientName = c.PatientName,
                RelationshipPatient = c.RelationshipPatient,
                CompanyId = c.CompanyId,
                PlanId = c.PlanId,
                CompanyName = c.CompanyName,
                PlanName = c.PlanName,
                AppointmentDate = c.AppointmentDate,
                SpecialtyName = c.SpecialtyName,
                City = c.City,
                Clinic = c.Clinic,
                Doctor = c.Doctor,
                User = c.User,
                EventDate = c.EventDate,
                SpecialtyType = c.SpecialtyType,
                Status = c.Status,
                PromotionBenefitName = c.PromotionBenefitName
            }));

            return response;
        }
        catch (Exception ex)
        {
            _logger.Error("Error en gRPC ObtenerCitasCustomerSupport", ex);
            throw new RpcException(new Status(StatusCode.Internal, $"Error al obtener citas: {ex.Message}"));
        }
    }

    /// <summary>
    /// Obtiene las gestiones de atención al cliente (customerService) desde CustomerSupport API
    /// </summary>
    public override async Task<SaludSa.Compartido.Grpc.ConexionExterna.ObtenerCustomerServiceCustomerSupportResponse> ObtenerCustomerServiceCustomerSupport(
        SaludSa.Compartido.Grpc.ConexionExterna.ObtenerCustomerServiceCustomerSupportRequest request,
        ServerCallContext context)
    {
        try
        {
            var registros = await _obtenerCustomerServiceCustomerSupportCasoDeUso.EjecutarAsync(
                request.ClientId,
                context.CancellationToken);

            var response = new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerCustomerServiceCustomerSupportResponse
            {
                Exito = true,
                Mensaje = "Atención al cliente obtenida exitosamente"
            };

            if (registros != null)
            {
                response.Registros.AddRange(registros.Select(r => new SaludSa.Compartido.Grpc.ConexionExterna.CustomerServiceCustomerSupportDto
                {
                    Title = r.Title ?? string.Empty,
                    CompanyId = (int)r.CompanyId,
                    CompanyName = r.CompanyName ?? string.Empty,
                    PlanId = (int)r.PlanId,
                    PlanName = r.PlanName ?? string.Empty,
                    EntryDate = r.EntryDate ?? string.Empty,
                    Observation = r.Observation ?? string.Empty,
                    OperatorName = r.Operator ?? string.Empty
                }));
            }

            return response;
        }
        catch (ArgumentException ex)
        {
            return new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerCustomerServiceCustomerSupportResponse
            {
                Exito = false,
                Mensaje = ex.Message
            };
        }
        catch (Exception ex)
        {
            _logger.Error("Error en gRPC ObtenerCustomerServiceCustomerSupport", ex);
            throw new RpcException(new Status(StatusCode.Internal, $"Error al obtener atención al cliente: {ex.Message}"));
        }
    }

    /// <summary>
    /// Obtiene las gestiones de campaña de bienvenida (welcomeCampaign) desde CustomerSupport API
    /// </summary>
    public override async Task<SaludSa.Compartido.Grpc.ConexionExterna.ObtenerWelcomeCampaignCustomerSupportResponse> ObtenerWelcomeCampaignCustomerSupport(
        SaludSa.Compartido.Grpc.ConexionExterna.ObtenerWelcomeCampaignCustomerSupportRequest request,
        ServerCallContext context)
    {
        try
        {
            var registros = await _obtenerWelcomeCampaignCustomerSupportCasoDeUso.EjecutarAsync(
                request.ClientId,
                context.CancellationToken);

            var response = new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerWelcomeCampaignCustomerSupportResponse
            {
                Exito = true,
                Mensaje = "Campaña de bienvenida obtenida exitosamente"
            };

            if (registros != null)
            {
                response.Registros.AddRange(registros.Select(r => new SaludSa.Compartido.Grpc.ConexionExterna.WelcomeCampaignCustomerSupportDto
                {
                    Title = r.Title ?? string.Empty,
                    CompanyId = (int)r.CompanyId,
                    CompanyName = r.CompanyName ?? string.Empty,
                    PlanId = (int)r.PlanId,
                    PlanName = r.PlanName ?? string.Empty,
                    EntryDate = r.EntryDate ?? string.Empty,
                    Observation = r.Observation ?? string.Empty,
                    OperatorName = r.Operator ?? string.Empty
                }));
            }

            return response;
        }
        catch (ArgumentException ex)
        {
            return new SaludSa.Compartido.Grpc.ConexionExterna.ObtenerWelcomeCampaignCustomerSupportResponse
            {
                Exito = false,
                Mensaje = ex.Message
            };
        }
        catch (Exception ex)
        {
            _logger.Error("Error en gRPC ObtenerWelcomeCampaignCustomerSupport", ex);
            throw new RpcException(new Status(StatusCode.Internal, $"Error al obtener campaña de bienvenida: {ex.Message}"));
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
                CertificateNumber = p.CertificateNumber,
                ProductId = p.ProductId,
                ProductName = p.ProductName,
                ProductGroupId = p.ProductGroupId,
                ProductGroupName = p.ProductGroupName,
                PlanId = p.PlanId,
                PlanName = p.PlanName,
                StateContractName = p.StateContractName
            });
        }
        return response;
    }

    /// <summary>
    /// Calcula el incentivo aplicando la regla del Motor de Reglas. Delegado en dominio MotorReglas (compatibilidad Function).
    /// </summary>
    public override async Task<SaludSa.Compartido.Grpc.ConexionExterna.CalcularReglaIncentivoResponse> CalcularReglaIncentivo(
        SaludSa.Compartido.Grpc.ConexionExterna.CalcularReglaIncentivoRequest request,
        ServerCallContext context)
    {
        try
        {
            var solicitud = new CalcularIncentivoReglaRequest
            {
                ParametrosRegla = request.ParametrosRegla.ToDictionary(
                    kvp => kvp.Key,
                    kvp => (object?)kvp.Value),
                Validaciones = request.Validaciones
                    .Select(v => new ValidacionReglaDto
                    {
                        Meta = (decimal)v.Meta,
                        Ganancia = (decimal)v.Ganancia,
                        Nivel = v.Nivel
                    })
                    .ToList()
            };

            var respuesta = await _calcularIncentivoPorReglaCasoDeUso
                .EjecutarAsync(solicitud, context.CancellationToken)
                .ConfigureAwait(false);

            return new SaludSa.Compartido.Grpc.ConexionExterna.CalcularReglaIncentivoResponse
            {
                Exito = true,
                Mensaje = "Incentivo calculado correctamente.",
                Incentivo = (double)respuesta.Incentivo
            };
        }
        catch (Exception ex)
        {
            _logger.Error(
                "[Incentivos] Error al calcular regla incentivo en gRPC",
                ex,
                new Dictionary<string, string>());
            return new SaludSa.Compartido.Grpc.ConexionExterna.CalcularReglaIncentivoResponse
            {
                Exito = false,
                Mensaje = "Error al calcular el incentivo.",
                Incentivo = 0
            };
        }
    }
#pragma warning restore CS0436
}
