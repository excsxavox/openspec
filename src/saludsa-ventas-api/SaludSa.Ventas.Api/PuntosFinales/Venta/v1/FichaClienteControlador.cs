using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Dtos.ConsultarActividadReciente;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para consultar información de la ficha del cliente
/// </summary>
[ApiController]
[Route("api/ventas/v1/ficha-cliente/")]
[Produces("application/json")]
public class FichaClienteControlador : ControllerBase
{
    private static readonly Guid GuidDefaultDesarrollo = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private const string ClaveLogAccion = "Accion";
    private const string ClaveLogIdCliente = "IdCliente";
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogNumeroIdentificacion = "NumeroIdentificacion";
    private const string ClaveLogIdSponsor = "IdSponsor";

    private readonly ILoggerPort _loggerEventGrid;
    private readonly IConsultarActividadRecienteCasoDeUso _consultarActividadRecienteCasoDeUso;
    private readonly IConsultarDatosClientePorSponsorCasoDeUso _consultarDatosClientePorSponsorCasoDeUso;
    private readonly IConsultarProductosClienteCasoDeUso _consultarProductosClienteCasoDeUso;
    private readonly IConsultarInfoClienteCasoDeUso _consultarInfoClienteCasoDeUso;
    private readonly IConsultarClientesListadoCasoDeUso _consultarClientesListadoCasoDeUso;
    private readonly IServicioIncidentesCustomerSupport _servicioIncidentesCustomerSupport;
    private readonly IServicioControlCalidadCustomerSupport _servicioControlCalidadCustomerSupport;
    private readonly IServicioCitasCustomerSupport _servicioCitasCustomerSupport;

    public FichaClienteControlador(
        ILoggerPort loggerEventGrid,
        IConsultarActividadRecienteCasoDeUso consultarActividadRecienteCasoDeUso,
        IConsultarDatosClientePorSponsorCasoDeUso consultarDatosClientePorSponsorCasoDeUso,
        IConsultarProductosClienteCasoDeUso consultarProductosClienteCasoDeUso,
        IConsultarInfoClienteCasoDeUso consultarInfoClienteCasoDeUso,
        IConsultarClientesListadoCasoDeUso consultarClientesListadoCasoDeUso,
        IServicioIncidentesCustomerSupport servicioIncidentesCustomerSupport,
        IServicioControlCalidadCustomerSupport servicioControlCalidadCustomerSupport,
        IServicioCitasCustomerSupport servicioCitasCustomerSupport)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _consultarActividadRecienteCasoDeUso = consultarActividadRecienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarActividadRecienteCasoDeUso));
        _consultarDatosClientePorSponsorCasoDeUso = consultarDatosClientePorSponsorCasoDeUso ?? throw new ArgumentNullException(nameof(consultarDatosClientePorSponsorCasoDeUso));
        _consultarProductosClienteCasoDeUso = consultarProductosClienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarProductosClienteCasoDeUso));
        _consultarInfoClienteCasoDeUso = consultarInfoClienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarInfoClienteCasoDeUso));
        _consultarClientesListadoCasoDeUso = consultarClientesListadoCasoDeUso ?? throw new ArgumentNullException(nameof(consultarClientesListadoCasoDeUso));
        _servicioIncidentesCustomerSupport = servicioIncidentesCustomerSupport ?? throw new ArgumentNullException(nameof(servicioIncidentesCustomerSupport));
        _servicioControlCalidadCustomerSupport = servicioControlCalidadCustomerSupport ?? throw new ArgumentNullException(nameof(servicioControlCalidadCustomerSupport));
        _servicioCitasCustomerSupport = servicioCitasCustomerSupport ?? throw new ArgumentNullException(nameof(servicioCitasCustomerSupport));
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
        [FromQuery] int limite = 10,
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
                return this.BadRequest("El idCliente es requerido");
            }
            // Validar límite
            if (limite <= 0 || limite > 100)
            {
                return this.BadRequest("El límite debe estar entre 1 y 100");
            }
            var request = new ConsultarActividadRecienteRequest
            {
                IdCliente = idCliente,
                Limite = limite
            };
            var respuesta = await _consultarActividadRecienteCasoDeUso.EjecutarAsync(request, cancellationToken);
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
                try
                {
                    var idCompaniaGuid = User.ObtenerIdCompania();
                    if (idCompaniaGuid.HasValue)
                    {
                        idSponsor = idCompaniaGuid.Value;
                    }
                }
                catch
                {
                    // Para desarrollo sin JWT, usar un GUID por defecto
                    idSponsor = GuidDefaultDesarrollo;
                }
            }
            // ============================================
            // CÓDIGO NUEVO: Usa caso de uso normal
            // ============================================
            var request = new ConsultarDatosClientePorSponsorRequest
            {
                NumeroIdentificacion = numeroIdentificacion,
                IdSponsor = idSponsor
            };
            var respuesta = await _consultarDatosClientePorSponsorCasoDeUso.EjecutarAsync(request, cancellationToken);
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
    /// Obtiene los productos (planes/pólizas) de un cliente
    /// </summary>
    /// <param name="numeroIdentificacion">Número de identificación del cliente (opcional)</param>
    /// <param name="idCliente">ID del cliente (opcional, alternativa a numeroIdentificacion)</param>
    /// <param name="soloActivos">Solo productos activos (default: false)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de productos del cliente</returns>
    [HttpGet("productos")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarProductosClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerProductosCliente(
        [FromQuery] string? numeroIdentificacion = null,
        [FromQuery] Guid? idCliente = null,
        [FromQuery] bool soloActivos = false,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de productos del cliente", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ObtenerProductosCliente" },
                { ClaveLogNumeroIdentificacion, numeroIdentificacion ?? "null" },
                { ClaveLogIdCliente, idCliente?.ToString() ?? "null" },
                { "SoloActivos", soloActivos.ToString() }
            });
            // Validar que al menos uno de los parámetros esté presente
            if (string.IsNullOrWhiteSpace(numeroIdentificacion) && !idCliente.HasValue)
            {
                return this.BadRequest("Debe proporcionar numeroIdentificacion o idCliente");
            }
            // Crear request para consultar productos (con cache automático)
            var request = new ConsultarProductosClienteRequest
            {
                NumeroIdentificacion = numeroIdentificacion,
                IdCliente = idCliente,
                SoloActivos = soloActivos
            };
            // Ejecutar consulta con cache (el cache se maneja automáticamente en el caso de uso)
            // El cache evita saturación de consultas a BD y servicios externos
            var respuesta = await _consultarProductosClienteCasoDeUso.EjecutarAsync(request, cancellationToken);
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
    /// Obtiene información completa del cliente incluyendo datos generales, contactos, direcciones y datos por sponsor
    /// </summary>
    /// <param name="numeroIdentificacion">Número de identificación del cliente (opcional)</param>
    /// <param name="idCliente">ID del cliente (opcional, alternativa a numeroIdentificacion)</param>
    /// <param name="incluirOpcionesSelects">Incluir opciones de selects (catálogos) en la respuesta (default: true)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Información completa del cliente</returns>
    [HttpGet("info")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarInfoClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerInfoCliente(
        [FromQuery] string? numeroIdentificacion = null,
        [FromQuery] Guid? idCliente = null,
        [FromQuery] bool incluirOpcionesSelects = true,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de información completa del cliente", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ObtenerInfoCliente" },
                { ClaveLogNumeroIdentificacion, numeroIdentificacion ?? "null" },
                { ClaveLogIdCliente, idCliente?.ToString() ?? "null" },
                { "IncluirOpcionesSelects", incluirOpcionesSelects.ToString() }
            });

            // Validar que al menos uno de los parámetros esté presente
            if (string.IsNullOrWhiteSpace(numeroIdentificacion) && !idCliente.HasValue)
            {
                return this.BadRequest("Debe proporcionar numeroIdentificacion o idCliente");
            }

            // ============================================
            // CÓDIGO NUEVO: Usa caso de uso normal
            // ============================================
            var request = new ConsultarInfoClienteRequest
            {
                NumeroIdentificacion = numeroIdentificacion,
                IdCliente = idCliente,
                IncluirOpcionesSelects = incluirOpcionesSelects
            };

            // Obtener información básica del cliente
            var respuesta = await _consultarInfoClienteCasoDeUso.EjecutarAsync(request, cancellationToken);

            // Construir Sponsors desde los productos del cliente
            var sponsors = await ConstruirSponsorsDesdeProductosAsync(numeroIdentificacion, idCliente, cancellationToken);

            // Combinar respuesta con sponsors
            respuesta = respuesta with
            {
                Sponsors = sponsors
            };

            return this.Ok(respuesta, "Información del cliente obtenida exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener información del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroIdentificacion, numeroIdentificacion ?? "null" },
                    { ClaveLogIdCliente, idCliente?.ToString() ?? "null" },
                    { ClaveLogMensaje, ex.Message }
                });

            return this.ErrorDesdeExcepcion(ex, "Error al obtener información del cliente");
        }
    }

    /// <summary>
    /// Construye la lista de sponsors con planes desde los productos del cliente
    /// </summary>
    private async Task<List<SponsorConPlanesDto>> ConstruirSponsorsDesdeProductosAsync(
        string? numeroIdentificacion,
        Guid? idCliente,
        CancellationToken cancellationToken)
    {
        try
        {
            // Obtener productos del cliente
            var productosRequest = new ConsultarProductosClienteRequest
            {
                NumeroIdentificacion = numeroIdentificacion,
                IdCliente = idCliente,
                SoloActivos = false // Obtener todos los productos para construir sponsors completos
            };

            var productosResponse = await _consultarProductosClienteCasoDeUso.EjecutarAsync(productosRequest, cancellationToken);

            // Obtener datos por sponsor para obtener los nombres de los sponsors
            var datosPorSponsorRequest = new ConsultarDatosClientePorSponsorRequest
            {
                NumeroIdentificacion = numeroIdentificacion,
                IdSponsor = null
            };

            var datosPorSponsorResponse = await _consultarDatosClientePorSponsorCasoDeUso.EjecutarAsync(datosPorSponsorRequest, cancellationToken);

            // Construir diccionario de sponsors por ID usando la lista de Sponsors con estadísticas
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
                    }
                );

            // Agrupar productos por sponsor
            // Nota: Como ProductoClienteDto no tiene información directa del sponsor,
            // agrupamos todos los productos bajo un sponsor único o distribuimos según lógica de negocio
            // Por ahora, agrupamos todos los productos bajo el primer sponsor encontrado
            if (sponsorsDict.Count > 0 && productosResponse.Productos.Count > 0)
            {
                var primerSponsorId = sponsorsDict.Keys.First();
                var primerSponsor = sponsorsDict[primerSponsorId];
                
                var planes = productosResponse.Productos.Select(p => new PlanSponsorDto
                {
                    NombrePlan = p.Nombre,
                    CodigoPoliza = p.IdPoliza,
                    Estado = p.Activo ? "Activo" : "Inactivo",
                    Rol = p.Rol,
                    Venta = new VentaPlanDto
                    {
                        FechaVenta = string.Empty, // No disponible en ProductoClienteDto
                        Certificado = p.Certificado
                    },
                    Cobertura = new CoberturaPlanDto
                    {
                        Desde = string.Empty, // No disponible en ProductoClienteDto
                        Hasta = p.FechaCoberturaHasta
                    },
                    Costos = new CostosPlanDto
                    {
                        Tarifa = ExtraerTarifaDecimal(p.Tarifa),
                        Moneda = "USD" // Asumir USD por defecto
                    },
                    DependientesAsociados = p.Dependientes.Count
                }).ToList();

                // Mantener las estadísticas que vienen de las ventas (ya calculadas en datosPorSponsorResponse.Sponsors)
                // y solo agregar los planes
                primerSponsor = primerSponsor with
                {
                    Planes = planes
                };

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
            // Retornar lista vacía en caso de error
            return new List<SponsorConPlanesDto>();
        }
    }

    /// <summary>
    /// Extrae el valor decimal de una tarifa formateada (ej: "$20.00" -> 20.00)
    /// </summary>
    private static decimal ExtraerTarifaDecimal(string tarifa)
    {
        if (string.IsNullOrWhiteSpace(tarifa))
            return 0m;

        // Remover símbolos de moneda y espacios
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
                return this.BadRequest("El idCliente es requerido");
            }

            var incidentes = await _servicioIncidentesCustomerSupport.ObtenerIncidentesAsync(idCliente, cancellationToken);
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
                return this.BadRequest("El idCliente es requerido");
            }

            var registros = await _servicioControlCalidadCustomerSupport.ObtenerControlCalidadAsync(idCliente, cancellationToken);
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
                return this.BadRequest("El idCliente es requerido");
            }

            var citas = await _servicioCitasCustomerSupport.ObtenerCitasAsync(idCliente, cancellationToken);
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
                ? Math.Max(1, Math.Min(request.TamanoPagina.Value, 1000))
                : 50;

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

            var respuesta = await _consultarClientesListadoCasoDeUso.EjecutarAsync(requestNormalizado, cancellationToken);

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
}
