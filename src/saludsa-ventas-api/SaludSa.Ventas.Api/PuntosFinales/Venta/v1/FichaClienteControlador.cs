using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para consultar información de la ficha del cliente
/// </summary>
[ApiController]
[Route("api/ventas/v1/ficha-cliente/")]
[Produces("application/json")]
public class FichaClienteControlador : ControllerBase
{
    private const string ClaveLogAccion = "Accion";
    private const string ClaveLogIdCliente = "IdCliente";
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogNumeroIdentificacion = "NumeroIdentificacion";
    private const string ClaveLogIdSponsor = "IdSponsor";
    private const string ClaveLogIdContratoAffinity = "IdContratoAffinity";
    private const string MensajeIdClienteRequerido = "El idCliente es requerido";

    private const int LimiteActividadRecienteDefault = 10;
    private const int LimiteActividadRecienteMax = 100;
    private const int TamanoPaginaClientesDefault = 50;
    private const int TamanoPaginaClientesMax = 1000;
    /// <summary>
    /// Tiempo máximo (segundos) para el endpoint /info-detalle-venta. Si se supera, se responde 504.
    /// </summary>
    private const int TimeoutInfoDetalleVentaSegundos = 20;
    private const string MonedaDefault = "USD";
    private const string EstadoPlanActivo = "Activo";
    private const string EstadoPlanInactivo = "Inactivo";

    /// <summary>
    /// Valor normalizado del rol de contraparte &quot;titular&quot; (query <c>rol</c> en contrapartes).
    /// </summary>
    private const string RolContraparteTitular = "titular";

    private const string ContentTypePdf = "application/pdf";

    private readonly ILoggerPort _loggerEventGrid;
    private readonly IDependenciasFichaClienteCasosDeUso _casosDeUso;
    private readonly IDependenciasServiciosCustomerSupportFichaCliente _serviciosCustomerSupport;
    private readonly IObtenerIdContratoAffinityPorIdVentaCasoDeUso _obtenerIdContratoAffinityPorIdVentaCasoDeUso;
    private readonly IServicioDependientes _servicioDependientes;
    private readonly IExportarPagosFichaClientePdfCasoDeUso _exportarPagosFichaClientePdfCasoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia del controlador de ficha de cliente.
    /// </summary>
    /// <param name="loggerEventGrid">Logger para Event Grid.</param>
    /// <param name="casosDeUso">Dependencias de casos de uso de ficha cliente.</param>
    /// <param name="serviciosCustomerSupport">Servicios de Customer Support.</param>
    /// <param name="obtenerIdContratoAffinityPorIdVentaCasoDeUso">Caso de uso para obtener IdContratoAffinity por idVenta.</param>
    /// <param name="servicioDependientes">Servicio para consultar dependientes (GET api/dependents/{idContratoAffinity}).</param>
    /// <param name="exportarPagosFichaClientePdfCasoDeUso">Caso de uso para exportar pagos (misma info que GET pagos) a PDF.</param>
    public FichaClienteControlador(
        ILoggerPort loggerEventGrid,
        IDependenciasFichaClienteCasosDeUso casosDeUso,
        IDependenciasServiciosCustomerSupportFichaCliente serviciosCustomerSupport,
        IObtenerIdContratoAffinityPorIdVentaCasoDeUso obtenerIdContratoAffinityPorIdVentaCasoDeUso,
        IServicioDependientes servicioDependientes,
        IExportarPagosFichaClientePdfCasoDeUso exportarPagosFichaClientePdfCasoDeUso)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _casosDeUso = casosDeUso ?? throw new ArgumentNullException(nameof(casosDeUso));
        _serviciosCustomerSupport = serviciosCustomerSupport ?? throw new ArgumentNullException(nameof(serviciosCustomerSupport));
        _obtenerIdContratoAffinityPorIdVentaCasoDeUso = obtenerIdContratoAffinityPorIdVentaCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerIdContratoAffinityPorIdVentaCasoDeUso));
        _servicioDependientes = servicioDependientes ?? throw new ArgumentNullException(nameof(servicioDependientes));
        _exportarPagosFichaClientePdfCasoDeUso = exportarPagosFichaClientePdfCasoDeUso ?? throw new ArgumentNullException(nameof(exportarPagosFichaClientePdfCasoDeUso));
    }

    /// <summary>
    /// Obtiene la actividad reciente de un cliente
    /// </summary>
    /// <param name="idCliente">ID del cliente (requerido)</param>
    /// <param name="limite">Cantidad máxima de registros a retornar (default: 10)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de actividades recientes</returns>
    [HttpGet("actividad-reciente")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarActividadRecienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerActividadReciente(
        [FromQuery] Guid idCliente,
        [FromQuery] int limite = LimiteActividadRecienteDefault,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de actividad reciente", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ObtenerActividadReciente" },
                { ClaveLogIdCliente, idCliente.ToString() },
                { "Limite", limite.ToString() }
            });
            // Validar que el ID del cliente esté presente
            if (idCliente == Guid.Empty)
            {
                return this.BadRequest(MensajeIdClienteRequerido);
            }
            // Validar límite
            if (limite <= 0 || limite > LimiteActividadRecienteMax)
            {
                return this.BadRequest($"El límite debe estar entre 1 y {LimiteActividadRecienteMax}");
            }
            var request = new ConsultarActividadRecienteRequest
            {
                IdCliente = idCliente,
                Limite = limite
            };
            var respuesta = await _casosDeUso.ConsultarActividadReciente.EjecutarAsync(request, cancellationToken);
            return this.Ok(respuesta, "Actividad reciente obtenida exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener actividad reciente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdCliente, idCliente.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });

            return this.ErrorDesdeExcepcion(ex, "Error al obtener actividad reciente");
        }
    }

    /// <summary>
    /// Obtiene datos de clientes agrupados por sponsor
    /// </summary>
    /// <param name="numeroIdentificacion">Número de identificación del cliente (opcional)</param>
    /// <param name="idSponsor">ID del sponsor para filtrar (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de clientes agrupados por sponsor</returns>
    [HttpGet("datos-por-sponsor")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarDatosClientePorSponsorResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerDatosClientePorSponsor(
        [FromQuery] string? numeroIdentificacion = null,
        [FromQuery] Guid? idSponsor = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de datos de cliente por sponsor", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ObtenerDatosClientePorSponsor" },
                { ClaveLogNumeroIdentificacion, numeroIdentificacion ?? "null" },
                { ClaveLogIdSponsor, idSponsor?.ToString() ?? "null" }
            });
            // Si no se proporciona ningún filtro, intentar obtener el ID del sponsor del token JWT
            if (string.IsNullOrWhiteSpace(numeroIdentificacion) && !idSponsor.HasValue)
            {
                var idCompaniaGuid = User.ObtenerIdCompania();
                if (idCompaniaGuid.HasValue)
                {
                    idSponsor = idCompaniaGuid.Value;
                }
            }

            if (string.IsNullOrWhiteSpace(numeroIdentificacion) && !idSponsor.HasValue)
            {
                return this.BadRequest("Debe proporcionar numeroIdentificacion, idSponsor o estar autenticado con IdCompania en el token.");
            }

            var request = new ConsultarDatosClientePorSponsorRequest
            {
                NumeroIdentificacion = numeroIdentificacion,
                IdSponsor = idSponsor
            };
            var respuesta = await _casosDeUso.ConsultarDatosClientePorSponsor.EjecutarAsync(request, cancellationToken);
            return this.Ok(respuesta, "Datos del cliente por sponsor obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener datos de cliente por sponsor",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroIdentificacion, numeroIdentificacion ?? "null" },
                    { ClaveLogIdSponsor, idSponsor?.ToString() ?? "null" },
                    { ClaveLogMensaje, ex.Message }
                });

            return this.ErrorDesdeExcepcion(ex, "Error al obtener datos de cliente por sponsor");
        }
    }

    /// <summary>
    /// Obtiene los sponsors (compañías) asociados a un cliente por número de identificación (cédula) o por ID (client_id).
    /// Incluye el sponsor del interviniente y los de las ventas donde el cliente participa como titular o contratante.
    /// Cuando <paramref name="esSponsor"/> es true, se filtra por la compañía del usuario: idSponsor (query) o IdCompania del token.
    /// </summary>
    /// <param name="numeroIdentificacion">Número de identificación del cliente (cédula). Opcional si se envía idCliente.</param>
    /// <param name="idCliente">ID del cliente (IdClientes). Opcional si se envía numeroIdentificacion.</param>
    /// <param name="esSponsor">True si el usuario es sponsor con compañía asignada y se debe devolver solo ese sponsor; false por defecto.</param>
    /// <param name="idSponsor">ID de la compañía para filtrar. Opcional cuando esSponsor es true; si no se envía se usa IdCompania del token.</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de sponsors con Id, Nombre y estadísticas (Titular, Contratante, Total)</returns>
    [HttpGet("sponsors")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarSponsorsPorClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerSponsorsPorCliente(
        [FromQuery] string? numeroIdentificacion = null,
        [FromQuery] Guid? idCliente = null,
        [FromQuery] bool esSponsor = false,
        [FromQuery] Guid? idSponsor = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var tieneCedula = !string.IsNullOrWhiteSpace(numeroIdentificacion);
            var tieneIdCliente = idCliente.HasValue && idCliente.Value != Guid.Empty;

            if (!tieneCedula && !tieneIdCliente)
            {
                return this.BadRequest("Debe proporcionar numeroIdentificacion o idCliente");
            }

            Guid? idSponsorFiltro = esSponsor ? (idSponsor ?? User.ObtenerIdCompania()) : null;

            _loggerEventGrid.Info("Consulta de sponsors por cliente", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ObtenerSponsorsPorCliente" },
                { ClaveLogNumeroIdentificacion, numeroIdentificacion ?? "null" },
                { ClaveLogIdCliente, idCliente?.ToString() ?? "null" },
                { "EsSponsor", esSponsor.ToString() },
                { ClaveLogIdSponsor, idSponsorFiltro?.ToString() ?? "null" }
            });

            var request = new ConsultarSponsorsPorClienteRequest
            {
                NumeroIdentificacion = tieneCedula ? numeroIdentificacion!.Trim() : null,
                IdCliente = tieneIdCliente ? idCliente : null,
                IdSponsor = idSponsorFiltro
            };
            var respuesta = await _casosDeUso.ConsultarSponsorsPorCliente.EjecutarAsync(request, cancellationToken);
            return this.Ok(respuesta, "Sponsors obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener sponsors del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroIdentificacion, numeroIdentificacion ?? "null" },
                    { ClaveLogIdCliente, idCliente?.ToString() ?? "null" },
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener sponsors del cliente");
        }
    }

    /// <summary>
    /// Obtiene los productos (planes/pólizas) de un cliente, activos e inactivos.
    /// Cuando esSponsor es true, filtra por la compañía del usuario (idSponsor o IdCompania del token).
    /// </summary>
    /// <param name="numeroIdentificacion">Número de identificación del cliente (opcional)</param>
    /// <param name="idCliente">ID del cliente (opcional, alternativa a numeroIdentificacion)</param>
    /// <param name="esSponsor">True si el usuario es sponsor con compañía asignada y se debe filtrar por esa compañía; false por defecto.</param>
    /// <param name="idSponsor">ID de la compañía para filtrar (opcional cuando esSponsor es true).</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de productos del cliente (activos e inactivos)</returns>
    [HttpGet("productos")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarProductosClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerProductosCliente(
        [FromQuery] string? numeroIdentificacion = null,
        [FromQuery] Guid? idCliente = null,
        [FromQuery] bool esSponsor = false,
        [FromQuery] Guid? idSponsor = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            Guid? idSponsorFiltro = esSponsor ? (idSponsor ?? User.ObtenerIdCompania()) : null;

            _loggerEventGrid.Info("Consulta de productos del cliente (activos e inactivos)", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ObtenerProductosCliente" },
                { ClaveLogNumeroIdentificacion, numeroIdentificacion ?? "null" },
                { ClaveLogIdCliente, idCliente?.ToString() ?? "null" },
                { "EsSponsor", esSponsor.ToString() },
                { ClaveLogIdSponsor, idSponsorFiltro?.ToString() ?? "null" }
            });
            // Validar que al menos uno de los parámetros esté presente
            if (string.IsNullOrWhiteSpace(numeroIdentificacion) && !idCliente.HasValue)
            {
                return this.BadRequest("Debe proporcionar numeroIdentificacion o idCliente");
            }
            // Crear request para consultar productos (activos e inactivos, con cache automático)
            var request = new ConsultarProductosClienteRequest
            {
                NumeroIdentificacion = numeroIdentificacion,
                IdCliente = idCliente,
                SoloActivos = false,
                IdSponsor = idSponsorFiltro
            };
            // Ejecutar consulta con cache (el cache se maneja automáticamente en el caso de uso)
            // El cache evita saturación de consultas a BD y servicios externos
            var respuesta = await _casosDeUso.ConsultarProductosCliente.EjecutarAsync(request, cancellationToken);
            return this.Ok(respuesta, "Productos del cliente obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener productos del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroIdentificacion, numeroIdentificacion ?? "null" },
                    { ClaveLogIdCliente, idCliente?.ToString() ?? "null" },
                    { ClaveLogMensaje, ex.Message }
                });

            return this.ErrorDesdeExcepcion(ex, "Error al obtener productos del cliente");
        }
    }

    /// <summary>
    /// Obtiene pagos e instalmentos por IdContratoAffinity (consulta a API externa).
    /// </summary>
    /// <param name="idContratoAffinity">ID del contrato en Affinity (requerido).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Pagos e instalmentos del contrato; Pagos puede ser null si no hay datos o hay error.</returns>
    [HttpGet("pagos")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarPagosInstalmentosResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerPagosInstalmentos(
        [FromQuery] long? idContratoAffinity = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (!idContratoAffinity.HasValue || idContratoAffinity.Value <= 0)
            {
                return this.BadRequest("El parámetro idContratoAffinity es requerido y debe ser un número mayor a 0.");
            }

            _loggerEventGrid.Info(
                "Consulta de pagos e instalmentos por IdContratoAffinity",
                new Dictionary<string, string>
                {
                    { ClaveLogAccion, "ObtenerPagosInstalmentos" },
                    { ClaveLogIdContratoAffinity, idContratoAffinity.Value.ToString() }
                });

            var request = new ConsultarPagosInstalmentosRequest(idContratoAffinity.Value);
            var respuesta = await _casosDeUso.ConsultarPagosInstalmentos.EjecutarAsync(request, cancellationToken);
            return this.Ok(respuesta, "Pagos e instalmentos obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener pagos e instalmentos",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdContratoAffinity, idContratoAffinity?.ToString() ?? "null" },
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener pagos e instalmentos");
        }
    }

    /// <summary>
    /// Exporta a PDF la misma información que GET pagos (pagos e instalmentos por IdContratoAffinity).
    /// </summary>
    /// <param name="idContratoAffinity">ID del contrato en Affinity (requerido).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Archivo PDF con totales y tabla de cuotas; 404 si no hay datos de pagos.</returns>
    [HttpGet("pagos/exportar-pdf")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarPagosFichaClientePdf(
        [FromQuery] long? idContratoAffinity = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (!idContratoAffinity.HasValue || idContratoAffinity.Value <= 0)
            {
                return this.BadRequest("El parámetro idContratoAffinity es requerido y debe ser un número mayor a 0.");
            }

            _loggerEventGrid.Info(
                "Exportar PDF pagos ficha cliente por IdContratoAffinity",
                new Dictionary<string, string>
                {
                    { ClaveLogAccion, "ExportarPagosFichaClientePdf" },
                    { ClaveLogIdContratoAffinity, idContratoAffinity.Value.ToString() }
                });

            var resultado = await _exportarPagosFichaClientePdfCasoDeUso.EjecutarAsync(idContratoAffinity.Value, cancellationToken);

            if (resultado == null)
            {
                return this.NotFound("No hay datos de pagos e instalmentos para el contrato indicado o falló la consulta.");
            }

            return File(resultado.Contenido, ContentTypePdf, resultado.NombreArchivo);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al exportar PDF de pagos ficha cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdContratoAffinity, idContratoAffinity?.ToString() ?? "null" },
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al exportar PDF de pagos");
        }
    }

    /// <summary>
    /// Obtiene pagos e instalmentos y dependientes por IdVenta: resuelve IdContratoAffinity, consulta PaymentInstallments y api/dependents/{idContratoAffinity}.
    /// </summary>
    /// <param name="idVenta">ID de la venta.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Pagos, instalmentos y dependientes del contrato; Pagos o Dependientes pueden ser null/vacíos si no hay datos o hay error.</returns>
    /// <response code="200">Pagos, instalmentos y dependientes obtenidos.</response>
    /// <response code="400">IdVenta inválido o venta sin IdContratoAffinity.</response>
    /// <response code="500">Error interno.</response>
    [HttpGet("ficha/pagos/{idVenta}")]
    [ProducesResponseType(typeof(RespuestaApi<FichaPagosPorVentaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerPagosInstalmentosPorIdVenta(
        [FromRoute] Guid idVenta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (idVenta == Guid.Empty)
            {
                return this.BadRequest("El idVenta es requerido y no puede ser vacío.");
            }

            var respuestaContrato = await _obtenerIdContratoAffinityPorIdVentaCasoDeUso.EjecutarAsync(idVenta, cancellationToken);
            if (!respuestaContrato.IdContratoAffinity.HasValue || respuestaContrato.IdContratoAffinity.Value <= 0)
            {
                return this.BadRequest("La venta no tiene IdContratoAffinity asociado o el valor no es válido para consultar pagos.");
            }

            var idContratoAffinity = respuestaContrato.IdContratoAffinity.Value;

            var requestPagos = new ConsultarPagosInstalmentosRequest(idContratoAffinity);
            var respuestaPagos = await _casosDeUso.ConsultarPagosInstalmentos.EjecutarAsync(requestPagos, cancellationToken);

            var dependientesExternos = await _servicioDependientes.ObtenerDependientesAsync(
                idContratoAffinity.ToString(),
                cancellationToken);
            var dependientes = dependientesExternos
                .Select(d => new DependienteDto
                {
                    Dependent_id = d.Dependent_id,
                    Identification_type = d.Identification_type,
                    Names = d.Names,
                    Surnames = d.Surnames,
                    Birthdate = DateTime.TryParse(d.Birthdate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var birthdate) ? birthdate : null,
                    Relationship = d.Relationship,
                    Gender = d.Gender,
                    Age = d.Age
                })
                .ToList();

            var respuesta = new FichaPagosPorVentaResponse(
                respuestaPagos.Pagos,
                dependientes);
            return this.Ok(respuesta, "Pagos, instalmentos y dependientes obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener pagos e instalmentos por idVenta",
                ex,
                new Dictionary<string, string>
                {
                    { "IdVenta", idVenta.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener pagos e instalmentos por venta");
        }
    }

    /// <summary>
    /// Obtiene información completa del cliente. Si se envía idClientes (desde sponsors), devuelve un ítem por cada idCliente con IdCliente e info para que el front agrupe por sponsor. Si no, busca por cédula y devuelve un ítem por cada cliente con esa cédula.
    /// </summary>
    /// <param name="numeroIdentificacion">Número de identificación (cédula) del cliente (requerido).</param>
    /// <param name="idClientes">IDs de cliente (desde GET sponsors). Si se envía, se devuelve un ítem por cada id con IdCliente e info.</param>
    /// <param name="incluirOpcionesSelects">Incluir opciones de selects (catálogos) en la respuesta (default: true).</param>
    /// <param name="idSponsor">ID de sponsor opcional para filtrar. Si no se envía, se usa la compañía del usuario (token).</param>
    /// <param name="idVenta">ID de venta opcional para resolver producto/contratante/titular/facturación por venta.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista de ítems (IdCliente, Info), una por cada cliente.</returns>
    [HttpGet("info")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarInfoClientePorCedulaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerInfoCliente(
        [FromQuery] string? numeroIdentificacion = null,
        [FromQuery] List<Guid>? idClientes = null,
        [FromQuery] bool incluirOpcionesSelects = true,
        [FromQuery] Guid? idSponsor = null,
        [FromQuery] Guid? idVenta = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var cedula = numeroIdentificacion?.Trim() ?? string.Empty;
            var tieneIdClientes = idClientes != null && idClientes.Count > 0;

            _loggerEventGrid.Info("Consulta de información completa del cliente", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ObtenerInfoCliente" },
                { ClaveLogNumeroIdentificacion, cedula },
                { "IncluirOpcionesSelects", incluirOpcionesSelects.ToString() },
                { ClaveLogIdSponsor, idSponsor?.ToString() ?? "null" }
            });

            if (string.IsNullOrEmpty(cedula) && !tieneIdClientes)
            {
                return this.BadRequest("Debe proporcionar numeroIdentificacion o idClientes.");
            }

            var idCompania = User.ObtenerIdCompania();
            var idSponsorFiltro = idSponsor ?? idCompania;

            if (!idSponsorFiltro.HasValue)
            {
                return this.BadRequest("Se requiere idSponsor en la consulta o autenticación con IdCompania en el token.");
            }

            var resultados = new List<ConsultarInfoClientePorCedulaItem>();

            if (tieneIdClientes)
            {
                // Solo info cliente e interviniente (datos generales, contacto, direcciones). Sin sponsors ni ficha venta para evitar demora.
                // Secuencial para no compartir el mismo DbContext entre tareas (evita "A second operation was started on this context instance").
                foreach (var idCliente in idClientes!)
                {
                    var request = new ConsultarInfoClienteRequest
                    {
                        NumeroIdentificacion = string.IsNullOrEmpty(cedula) ? null : cedula,
                        IdCliente = idCliente,
                        IncluirOpcionesSelects = incluirOpcionesSelects,
                        IdSponsor = idSponsorFiltro,
                        IdVenta = idVenta,
                        Rol = null
                    };

                    var respuesta = await _casosDeUso.ConsultarInfoCliente.EjecutarAsync(request, cancellationToken);
                    resultados.Add(new ConsultarInfoClientePorCedulaItem(idCliente, respuesta));
                }
            }
            else
            {
                var request = new ConsultarInfoClienteRequest
                {
                    NumeroIdentificacion = cedula,
                    IdCliente = null,
                    IncluirOpcionesSelects = incluirOpcionesSelects,
                    IdSponsor = idSponsorFiltro,
                    IdVenta = idVenta,
                    Rol = null
                };

                var items = await _casosDeUso.ConsultarInfoCliente.EjecutarPorCedulaAsync(cedula, request, cancellationToken);

                foreach (var item in items)
                {
                    var (infoProducto, infoContratante, infoTitular, datosFacturacion) = await _casosDeUso.ObtenerFichaVentaCliente.EjecutarAsync(
                        item.IdCliente, idVenta, cancellationToken);

                    var respuestaEnriquecida = item.Info with
                    {
                        InformacionProducto = infoProducto,
                        InformacionContratante = infoContratante,
                        InformacionTitular = infoTitular,
                        DatosFacturacion = datosFacturacion
                    };
                    resultados.Add(new ConsultarInfoClientePorCedulaItem(item.IdCliente, respuestaEnriquecida));
                }
            }

            var respuestaPorCedula = ConstruirRespuestaInfoCliente(resultados, incluirOpcionesSelects);
            return this.Ok(respuestaPorCedula, "Información del cliente obtenida exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener información del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroIdentificacion, numeroIdentificacion ?? "null" },
                    { ClaveLogMensaje, ex.Message }
                });

            return this.ErrorDesdeExcepcion(ex, "Error al obtener información del cliente");
        }
    }

    /// <summary>
    /// Construye la respuesta de información de cliente con opciones de selects en la raíz (sin repetir en cada ítem).
    /// </summary>
    private static ConsultarInfoClientePorCedulaResponse ConstruirRespuestaInfoCliente(
        List<ConsultarInfoClientePorCedulaItem> resultados,
        bool incluirOpcionesSelects)
    {
        var opcionesSelects = resultados.Count > 0 && incluirOpcionesSelects
            ? resultados[0].Info.OpcionesSelects
            : null;
        var resultadosSinOpcionesEnItem = resultados
            .Select(r => new ConsultarInfoClientePorCedulaItem(r.IdCliente, r.Info with { OpcionesSelects = null }))
            .ToList();
        return new ConsultarInfoClientePorCedulaResponse(resultadosSinOpcionesEnItem, opcionesSelects);
    }

    /// <summary>
    /// Obtiene el detalle de una venta en formato estructurado para el panel "Ver Detalles".
    /// Retorna producto, contratante, facturacion, coberturasBeneficios, productoEspecificaciones y bienAsegurado.
    /// Usa los mismos parámetros que el endpoint /info (idCliente, rol, idVenta).
    /// </summary>
    /// <param name="idCliente">ID del cliente (requerido).</param>
    /// <param name="idVenta">ID de la venta (opcional). Si es null, se usa la primera venta completada del cliente.</param>
    /// <param name="rol">Rol del cliente (opcional, para consistencia con /info).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Objeto con producto, contratante, facturacion, coberturasBeneficios, productoEspecificaciones y bienAsegurado.</returns>
    [HttpGet("info-detalle-venta")]
    [ProducesResponseType(typeof(RespuestaApi<DetalleVentaFichaClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status504GatewayTimeout)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerDetalleVentaFichaCliente(
        [FromQuery] Guid idCliente,
        [FromQuery] Guid? idVenta = null,
        [FromQuery] string? rol = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (idCliente == Guid.Empty)
            {
                return this.BadRequest("El idCliente es requerido.");
            }

            _loggerEventGrid.Info("Consulta de detalle de venta para ficha cliente", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ObtenerDetalleVentaFichaCliente" },
                { ClaveLogIdCliente, idCliente.ToString() },
                { "IdVenta", idVenta?.ToString() ?? "null" }
            });

            // Timeout para no esperar ~1 minuto cuando gRPC o BD no responden.
            using var ctsTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            ctsTimeout.CancelAfter(TimeSpan.FromSeconds(TimeoutInfoDetalleVentaSegundos));
            var tokenConTimeout = ctsTimeout.Token;

            var respuesta = await _casosDeUso.ObtenerDetalleVentaFichaCliente.EjecutarAsync(idCliente, idVenta, tokenConTimeout);
            return this.Ok(respuesta, "Detalle de venta obtenido exitosamente");
        }
        catch (OperationCanceledException)
        {
            _loggerEventGrid.Warning(
                "Timeout al obtener detalle de venta: se superó el tiempo máximo de espera",
                new Dictionary<string, string>
                {
                    { ClaveLogIdCliente, idCliente.ToString() },
                    { "TimeoutSegundos", TimeoutInfoDetalleVentaSegundos.ToString() }
                });
            var respuestaTimeout = RespuestaApi.Error(
                504,
                "La consulta de detalle de venta superó el tiempo máximo de espera. Verifique que los servicios de catálogos y base de datos estén disponibles.",
                new List<string> { $"Timeout de {TimeoutInfoDetalleVentaSegundos} segundos." });
            return new ObjectResult(respuestaTimeout) { StatusCode = StatusCodes.Status504GatewayTimeout };
        }
        catch (Exception ex) when (ex.InnerException is OperationCanceledException)
        {
            _loggerEventGrid.Warning(
                "Timeout al obtener detalle de venta (operación cancelada)",
                new Dictionary<string, string>
                {
                    { ClaveLogIdCliente, idCliente.ToString() },
                    { "TimeoutSegundos", TimeoutInfoDetalleVentaSegundos.ToString() }
                });
            var respuestaTimeout = RespuestaApi.Error(
                504,
                "La consulta de detalle de venta superó el tiempo máximo de espera.",
                new List<string> { $"Timeout de {TimeoutInfoDetalleVentaSegundos} segundos." });
            return new ObjectResult(respuestaTimeout) { StatusCode = StatusCodes.Status504GatewayTimeout };
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener detalle de venta",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdCliente, idCliente.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });

            return this.ErrorDesdeExcepcion(ex, "Error al obtener detalle de venta");
        }
    }

    /// <summary>
    /// Obtiene la contraparte según el rol del cliente: si es titular devuelve el contratante de la venta;
    /// si es contratante devuelve la lista de titulares de las ventas asignadas.
    /// </summary>
    /// <param name="idCliente">ID del cliente (titular o contratante).</param>
    /// <param name="rol">Rol: "titular", "contratante" o ambos separados por coma (p. ej. "titular,contratante") para obtener contratante y titulares en una sola respuesta.</param>
    /// <param name="idVenta">ID de venta opcional; cuando rol es titular, si se envía se usa esta venta para obtener el contratante.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    [HttpGet("contrapartes")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarContrapartesFichaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerContrapartesFicha(
        [FromQuery] Guid idCliente,
        [FromQuery] string rol,
        [FromQuery] Guid? idVenta = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (idCliente == Guid.Empty)
            {
                return this.BadRequest("El idCliente es requerido.");
            }

            var rolTrim = rol?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(rolTrim))
            {
                return this.BadRequest("El rol es requerido (titular, contratante o titular,contratante).");
            }

            if (!TryNormalizarRolContrapartes(rol, out var rolNormalizado))
            {
                return this.BadRequest("El rol debe ser 'titular', 'contratante' o ambos separados por coma (p. ej. titular,contratante).");
            }

            var request = new ConsultarContrapartesFichaRequest
            {
                IdCliente = idCliente,
                Rol = rolNormalizado,
                IdVenta = idVenta
            };
            var respuesta = await _casosDeUso.ConsultarContrapartesFicha.EjecutarAsync(request, cancellationToken);
            return this.Ok(respuesta, "Contrapartes obtenidas exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener contrapartes de ficha",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdCliente, idCliente.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener contrapartes");
        }
    }

    /// <summary>
    /// Construye la lista de sponsors con planes desde los productos del cliente.
    /// En el controlador para evitar dependencia circular con IConsultarProductosClienteCasoDeUso.
    /// </summary>
    private async Task<List<SponsorConPlanesDto>> ConstruirSponsorsDesdeProductosAsync(
        string? numeroIdentificacion,
        Guid? idCliente,
        Guid? idSponsorFiltro,
        CancellationToken cancellationToken)
    {
        try
        {
            var productosRequest = new ConsultarProductosClienteRequest
            {
                NumeroIdentificacion = numeroIdentificacion,
                IdCliente = idCliente,
                SoloActivos = false,
                IdSponsor = idSponsorFiltro
            };

            var productosResponse = await _casosDeUso.ConsultarProductosCliente.EjecutarAsync(productosRequest, cancellationToken);

            var datosPorSponsorRequest = new ConsultarDatosClientePorSponsorRequest
            {
                NumeroIdentificacion = numeroIdentificacion,
                IdSponsor = idSponsorFiltro
            };

            var datosPorSponsorResponse = await _casosDeUso.ConsultarDatosClientePorSponsor.EjecutarAsync(datosPorSponsorRequest, cancellationToken);

            var sponsorsDict = datosPorSponsorResponse.Sponsors
                .ToDictionary(
                    s => s.Id,
                    s => new SponsorConPlanesDto
                    {
                        Nombre = s.Nombre,
                        Resumen = new ResumenSponsorDto
                        {
                            Titulares = s.Titular,
                            Contratantes = s.Contratante,
                            Total = s.Total
                        },
                        Planes = new List<PlanSponsorDto>()
                    });

            if (sponsorsDict.Count > 0 && productosResponse.Productos.Count > 0)
            {
                var primerSponsorId = sponsorsDict.Keys.First();
                var primerSponsor = sponsorsDict[primerSponsorId];

                var planes = productosResponse.Productos.Select(p => new PlanSponsorDto
                {
                    NombrePlan = p.Nombre,
                    CodigoPoliza = p.IdPoliza,
                    Estado = p.Activo ? EstadoPlanActivo : EstadoPlanInactivo,
                    Rol = p.Rol,
                    Venta = new VentaPlanDto
                    {
                        FechaVenta = p.FechaVenta,
                        Certificado = p.Certificado
                    },
                    Cobertura = new CoberturaPlanDto
                    {
                        Desde = p.FechaCoberturaDesde,
                        Hasta = p.FechaCoberturaHasta
                    },
                    Costos = new CostosPlanDto
                    {
                        Tarifa = ExtraerTarifaDecimal(p.Tarifa),
                        Moneda = MonedaDefault
                    },
                    DependientesAsociados = p.Dependientes.Count
                }).ToList();

                primerSponsor = primerSponsor with { Planes = planes };
                sponsorsDict[primerSponsorId] = primerSponsor;
            }

            return sponsorsDict.Values.ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al construir sponsors desde productos",
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroIdentificacion, numeroIdentificacion ?? "null" },
                    { ClaveLogIdCliente, idCliente?.ToString() ?? "null" },
                    { ClaveLogMensaje, ex.Message }
                });
            return new List<SponsorConPlanesDto>();
        }
    }

    /// <summary>
    /// Extrae el valor decimal de una tarifa formateada (ej: "$20.00" -> 20.00).
    /// </summary>
    private static decimal ExtraerTarifaDecimal(string tarifa)
    {
        if (string.IsNullOrWhiteSpace(tarifa))
            return 0m;

        var numeroLimpio = tarifa
            .Replace("$", "")
            .Replace("USD", "")
            .Replace(" ", "")
            .Trim();

        if (decimal.TryParse(numeroLimpio, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var resultado))
            return resultado;

        return 0m;
    }

    /// <summary>
    /// Obtiene los incidentes de un cliente desde CustomerSupport API (vía Conexión Externa)
    /// </summary>
    /// <param name="idCliente">ID del cliente (client_id en CustomerSupport)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de incidentes del cliente</returns>
    /// <response code="200">Lista de incidentes obtenida exitosamente</response>
    /// <response code="400">idCliente vacío o inválido</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpGet("incidentes")]
    [ProducesResponseType(typeof(RespuestaApi<List<IncidenteExternoDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerIncidentes(
        [FromQuery] string idCliente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(idCliente))
            {
                return this.BadRequest(MensajeIdClienteRequerido);
            }

            var incidentes = await _serviciosCustomerSupport.Incidentes.ObtenerIncidentesAsync(idCliente, cancellationToken);
            return this.Ok(incidentes, "Incidentes obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener incidentes", ex);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener incidentes");
        }
    }

    /// <summary>
    /// Obtiene el control de calidad de un cliente desde CustomerSupport API (vía Conexión Externa)
    /// </summary>
    /// <param name="idCliente">ID del cliente (client_id en CustomerSupport)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de registros de control de calidad del cliente</returns>
    /// <response code="200">Lista de control de calidad obtenida exitosamente</response>
    /// <response code="400">idCliente vacío o inválido</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpGet("control-calidad")]
    [ProducesResponseType(typeof(RespuestaApi<List<ControlCalidadExternoDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerControlCalidad(
        [FromQuery] string idCliente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(idCliente))
            {
                return this.BadRequest(MensajeIdClienteRequerido);
            }

            var registros = await _serviciosCustomerSupport.ControlCalidad.ObtenerControlCalidadAsync(idCliente, cancellationToken);
            return this.Ok(registros, "Control de calidad obtenido exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener control de calidad", ex);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener control de calidad");
        }
    }

    /// <summary>
    /// Obtiene las citas de un cliente desde CustomerSupport API (vía Conexión Externa)
    /// </summary>
    /// <param name="idCliente">ID del cliente (client_id en CustomerSupport)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de citas del cliente</returns>
    /// <response code="200">Lista de citas obtenida exitosamente</response>
    /// <response code="400">idCliente vacío o inválido</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpGet("citas")]
    [ProducesResponseType(typeof(RespuestaApi<List<CitaExternoDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerCitas(
        [FromQuery] string idCliente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(idCliente))
            {
                return this.BadRequest(MensajeIdClienteRequerido);
            }

            var citas = await _serviciosCustomerSupport.Citas.ObtenerCitasAsync(idCliente, cancellationToken);
            return this.Ok(citas, "Citas obtenidas exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener citas", ex);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener citas");
        }
    }

    /// <summary>
    /// Obtiene la lista de clientes con información resumida
    /// </summary>
    /// <param name="request">Request con parámetros de paginación y filtros</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista paginada de clientes</returns>
    [HttpPost("clientes")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ClienteListadoDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerClientes(
        [FromBody] ConsultarClientesListadoRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            request ??= new ConsultarClientesListadoRequest();

            var paginaNormalizada = request.Pagina.HasValue ? Math.Max(1, request.Pagina.Value) : 1;
            var tamanoPaginaNormalizado = request.TamanoPagina.HasValue
                ? Math.Max(1, Math.Min(request.TamanoPagina.Value, TamanoPaginaClientesMax))
                : TamanoPaginaClientesDefault;

            _loggerEventGrid.Info("Consulta de clientes", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ObtenerClientes" },
                { "Pagina", paginaNormalizada.ToString() },
                { "TamanoPagina", tamanoPaginaNormalizado.ToString() },
                { ClaveLogIdSponsor, request.IdSponsor?.ToString() ?? "null" },
                { "Busqueda", request.Busqueda ?? "null" }
            });

            var requestNormalizado = new ConsultarClientesListadoRequest
            {
                Pagina = paginaNormalizada,
                TamanoPagina = tamanoPaginaNormalizado,
                IdSponsor = request.IdSponsor,
                Busqueda = request.Busqueda
            };

            var respuesta = await _casosDeUso.ConsultarClientesListado.EjecutarAsync(requestNormalizado, cancellationToken);

            return this.OkPaginado(
                respuesta.Clientes,
                respuesta.TotalRegistros,
                respuesta.Pagina ?? paginaNormalizada,
                respuesta.TamanoPagina ?? tamanoPaginaNormalizado,
                "Clientes obtenidos exitosamente"
            );
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener clientes",
                ex,
                new Dictionary<string, string>
                {
                    { "Pagina", request?.Pagina?.ToString() ?? "null" },
                    { "TamanoPagina", request?.TamanoPagina?.ToString() ?? "null" },
                    { ClaveLogIdSponsor, request?.IdSponsor?.ToString() ?? "null" },
                    { "Busqueda", request?.Busqueda ?? "null" },
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener clientes");
        }
    }

    /// <summary>
    /// Valida y normaliza el query <c>rol</c> para contrapartes: "titular", "contratante" o ambos separados por coma.
    /// </summary>
    /// <param name="rol">Valor recibido del query string.</param>
    /// <param name="rolNormalizado">Salida: "titular", "contratante" o "titular,contratante".</param>
    /// <returns>True si el valor es válido.</returns>
    private static bool TryNormalizarRolContrapartes(string? rol, out string rolNormalizado)
    {
        rolNormalizado = string.Empty;
        var rolTrim = rol?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(rolTrim))
        {
            return false;
        }

        var partes = rolTrim.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var tokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in partes)
        {
            if (string.Equals(p, RolContraparteTitular, StringComparison.OrdinalIgnoreCase))
            {
                tokens.Add(RolContraparteTitular);
            }
            else if (string.Equals(p, "contratante", StringComparison.OrdinalIgnoreCase))
            {
                tokens.Add("contratante");
            }
            else
            {
                return false;
            }
        }

        if (tokens.Count == 0)
        {
            return false;
        }

        if (tokens.Count == 1)
        {
            rolNormalizado = tokens.Contains(RolContraparteTitular) ? RolContraparteTitular : "contratante";
            return true;
        }

        rolNormalizado = $"{RolContraparteTitular},contratante";
        return true;
    }
}
