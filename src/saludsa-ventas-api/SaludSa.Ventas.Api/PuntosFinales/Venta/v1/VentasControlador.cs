using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Infraestructura.CasosDeUso;
using SaludSa.Ventas.Infraestructura.Servicios;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para la gestión de ventas
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class VentasControlador : ControllerBase
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogAccion = "Accion";
    private const string UsuarioSistema = "sistema";
    private const string MensajeErrorGuardarVentaCompleta = "Error al guardar venta completa";
    private const string MensajeErrorActualizarVentaCompleta = "Error al actualizar venta completa";
    private const string MensajeErrorConsultarVentasCompletas = "Error al consultar ventas completas";
    private static readonly Guid GuidDefaultDesarrollo = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private const string MensajeErrorAutorizacion = "Error de autorización";

    private readonly ILoggerPort _loggerEventGrid;
    private readonly ICambiarEstadoVentaCasoDeUso _cambiarEstadoCasoDeUso;
    private readonly IConsultarVentasPendientesCasoDeUso _consultarPendientesCasoDeUso;
    private readonly IReabrirVentaPendienteCasoDeUso _reabrirVentaCasoDeUso;
    private readonly IConsultarVentasRealizadasCasoDeUso _consultarRealizadasCasoDeUso;
    private readonly GuardarVentaCompletaCasoDeUso _guardarVentaCompletaCasoDeUso;
    private readonly ActualizarVentaCompletaCasoDeUso _actualizarVentaCompletaCasoDeUso;
    private readonly ConsultarVentasCompletasCasoDeUso _consultarVentasCompletasCasoDeUso;
    private readonly RenovarVentaCasoDeUso _renovarVentaCasoDeUso;
    private readonly CrearVentaConClienteCasoDeUso _crearVentaConClienteCasoDeUso;
    private readonly ObtenerClientePorCedulaCasoDeUso _obtenerClientePorCedulaCasoDeUso;
    private readonly IAgregarMetodoPagoCasoDeUso _agregarMetodoPagoCasoDeUso;
    private readonly ExcelExportVentasService _excelExportService;

    public VentasControlador(
        ILoggerPort loggerEventGrid,
        ICambiarEstadoVentaCasoDeUso cambiarEstadoCasoDeUso,
        IConsultarVentasPendientesCasoDeUso consultarPendientesCasoDeUso,
        IReabrirVentaPendienteCasoDeUso reabrirVentaCasoDeUso,
        IConsultarVentasRealizadasCasoDeUso consultarRealizadasCasoDeUso,
        GuardarVentaCompletaCasoDeUso guardarVentaCompletaCasoDeUso,
        ActualizarVentaCompletaCasoDeUso actualizarVentaCompletaCasoDeUso,
        ConsultarVentasCompletasCasoDeUso consultarVentasCompletasCasoDeUso,
        RenovarVentaCasoDeUso renovarVentaCasoDeUso,
        CrearVentaConClienteCasoDeUso crearVentaConClienteCasoDeUso,
        ObtenerClientePorCedulaCasoDeUso obtenerClientePorCedulaCasoDeUso,
        IAgregarMetodoPagoCasoDeUso agregarMetodoPagoCasoDeUso,
        ExcelExportVentasService excelExportService)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _cambiarEstadoCasoDeUso = cambiarEstadoCasoDeUso ?? throw new ArgumentNullException(nameof(cambiarEstadoCasoDeUso));
        _consultarPendientesCasoDeUso = consultarPendientesCasoDeUso ?? throw new ArgumentNullException(nameof(consultarPendientesCasoDeUso));
        _reabrirVentaCasoDeUso = reabrirVentaCasoDeUso ?? throw new ArgumentNullException(nameof(reabrirVentaCasoDeUso));
        _consultarRealizadasCasoDeUso = consultarRealizadasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarRealizadasCasoDeUso));
        _guardarVentaCompletaCasoDeUso = guardarVentaCompletaCasoDeUso ?? throw new ArgumentNullException(nameof(guardarVentaCompletaCasoDeUso));
        _actualizarVentaCompletaCasoDeUso = actualizarVentaCompletaCasoDeUso ?? throw new ArgumentNullException(nameof(actualizarVentaCompletaCasoDeUso));
        _consultarVentasCompletasCasoDeUso = consultarVentasCompletasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasCompletasCasoDeUso));
        _renovarVentaCasoDeUso = renovarVentaCasoDeUso ?? throw new ArgumentNullException(nameof(renovarVentaCasoDeUso));
        _crearVentaConClienteCasoDeUso = crearVentaConClienteCasoDeUso ?? throw new ArgumentNullException(nameof(crearVentaConClienteCasoDeUso));
        _obtenerClientePorCedulaCasoDeUso = obtenerClientePorCedulaCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerClientePorCedulaCasoDeUso));
        _agregarMetodoPagoCasoDeUso = agregarMetodoPagoCasoDeUso ?? throw new ArgumentNullException(nameof(agregarMetodoPagoCasoDeUso));
        _excelExportService = excelExportService ?? throw new ArgumentNullException(nameof(excelExportService));
    }

    /// <summary>
    /// Cambia el estado de una venta
    /// Estados válidos: 0=Eliminada, 1=Pendiente, 2=EnProceso, 3=Aprobada, 4=Rechazada, 5=Completada, 6=Cancelada
    /// </summary>
    /// <param name="ventaId">ID de la venta</param>
    /// <param name="request">Datos para cambiar el estado</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con el nuevo estado de la venta</returns>
    [HttpPut("{ventaId}/estado")]
    [ProducesResponseType(typeof(CambiarEstadoVentaResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(
        Guid ventaId,
        [FromBody] CambiarEstadoVentaRequest request,
        CancellationToken cancellationToken)
    {

        // Validar que el VentaId del request coincida con el de la ruta
        if (request.VentaId != ventaId)
        {
            return BadRequest(new
            {
                error = "El VentaId del body no coincide con el de la ruta",
                ventaIdRuta = ventaId,
                ventaIdBody = request.VentaId
            });
        }

        var resultado = await _cambiarEstadoCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (resultado.EsFallido)
        {
            return BadRequest(new { errores = resultado.Errores });
        }

        return Ok(resultado.Valor);
    }

    /// <summary>
    /// Consulta las ventas pendientes de un usuario
    /// </summary>
    /// <param name="usuarioId">ID del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ventas pendientes</returns>
    [HttpGet("pendientes")]
    [ProducesResponseType(typeof(ConsultarVentasPendientesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConsultarPendientes(
        [FromQuery] int usuarioId,
        CancellationToken cancellationToken)
    {
        var request = new ConsultarVentasPendientesRequest
        {
            UsuarioId = usuarioId
        };

        var resultado = await _consultarPendientesCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (resultado.EsFallido)
        {
            return BadRequest(new { errores = resultado.Errores });
        }

        return Ok(resultado.Valor);
    }

    /// <summary>
    /// Reabre una venta pendiente que fue cerrada
    /// </summary>
    /// <param name="ventaId">ID de la venta a reabrir</param>
    /// <param name="usuarioId">ID del usuario que realiza la acción</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado de la operación</returns>
    [HttpPut("{ventaId}/reabrir")]
    [ProducesResponseType(typeof(ReabrirVentaPendienteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reabrir(
        Guid ventaId,
        [FromQuery] int usuarioId,
        CancellationToken cancellationToken)
    {
        var request = new ReabrirVentaPendienteRequest
        {
            VentaId = ventaId,
            UsuarioId = usuarioId
        };

        var resultado = await _reabrirVentaCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (resultado.EsFallido)
        {
            return BadRequest(new { errores = resultado.Errores });
        }

        return Ok(resultado.Valor);
    }

    /// <summary>
    /// Consulta las ventas realizadas (completadas) de un usuario
    /// </summary>
    /// <param name="usuarioId">ID del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ventas realizadas</returns>
    [HttpGet("realizadas")]
    [ProducesResponseType(typeof(ConsultarVentasRealizadasResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConsultarRealizadas(
        [FromQuery] int usuarioId,
        CancellationToken cancellationToken)
    {
        var request = new ConsultarVentasRealizadasRequest
        {
            UsuarioId = usuarioId
        };

        var resultado = await _consultarRealizadasCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (resultado.EsFallido)
        {
            return BadRequest(new { errores = resultado.Errores });
        }

        return Ok(resultado.Valor);
    }

    /// <summary>
    /// Crea contratante, titular, facturación y opcionalmente una venta
    /// Si solo se envía idPersonas, el cliente/persona ya existe y se usa ese ID
    /// Si se intenta crear venta con campos faltantes, se informa qué falta
    /// </summary>
    [HttpPost("ventas-con-cliente")]
    [ProducesResponseType(typeof(RespuestaApi<CrearVentaConClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<CrearVentaConClienteResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearVentaConCliente(
        [FromBody] CrearVentaConClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Creación de cliente con venta opcional", new Dictionary<string, string>
            {
                { ClaveLogAccion, "CrearVentaConCliente" },
                { "Contratante", (request.Contratante != null).ToString() },
                { "Titular", (request.Titular != null).ToString() },
                { "Facturacion", (request.Facturacion != null).ToString() },
                { "Venta", (request.Venta != null).ToString() }
            });

            var idCompania = User.ObtenerIdCompania() 
                ?? GuidDefaultDesarrollo;
            var usuarioAuditoria = User.Identity?.Name ?? UsuarioSistema;

            var resultado = await _crearVentaConClienteCasoDeUso.EjecutarAsync(
                request,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al procesar solicitud", resultado.Errores);
            }

            var response = resultado.Valor!;

            // Si se creó venta, retornar 201 Created
            if (response.Venta != null)
            {
                return this.Created(response, response.Mensaje);
            }

            // Si solo se guardó cliente (con o sin campos faltantes), retornar 200 OK
            return this.Ok(response, response.Mensaje);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al crear cliente con venta",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al procesar solicitud");
        }
    }

    /// <summary>
    /// Obtiene toda la información del cliente por número de identificación (cédula)
    /// </summary>
    [HttpGet("cliente-por-cedula")]
    [ProducesResponseType(typeof(RespuestaApi<ObtenerClientePorCedulaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerClientePorCedula(
        [FromQuery] string numeroIdentificacion,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de cliente por cédula", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ObtenerClientePorCedula" },
                { "NumeroIdentificacion", numeroIdentificacion }
            });

            var idCompania = User.ObtenerIdCompania() 
                ?? GuidDefaultDesarrollo;

            var resultado = await _obtenerClientePorCedulaCasoDeUso.EjecutarAsync(
                numeroIdentificacion,
                idCompania,
                cancellationToken);

            if (resultado.EsFallido)
            {
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Cliente no encontrado", resultado.Errores);
                }
                return this.BadRequest("Error al obtener cliente", resultado.Errores);
            }

            return this.Ok(resultado.Valor, resultado.Valor!.Mensaje);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener cliente por cédula",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener cliente");
        }
    }

    /// <summary>
    /// Crea una venta completa con todas sus relaciones
    /// </summary>
    [HttpPost("ventas")]
    [ProducesResponseType(typeof(RespuestaApi<GuardarVentaCompletaResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearVentaCompleta(
        [FromBody] GuardarVentaCompletaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Creación de venta completa", new Dictionary<string, string>
            {
                { ClaveLogAccion, "CrearVentaCompleta" }
            });

            // Obtener del token JWT (temporalmente permite valor por defecto en desarrollo)
            var idCompania = User.ObtenerIdCompania() 
                ?? GuidDefaultDesarrollo; // Valor por defecto para desarrollo
            var usuarioAuditoria = User.Identity?.Name ?? UsuarioSistema;

            var resultado = await _guardarVentaCompletaCasoDeUso.EjecutarAsync(
                request,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest(MensajeErrorGuardarVentaCompleta, resultado.Errores);
            }

            // Para POST, siempre retornar 201 Created
            return this.Created(resultado.Valor, "Venta completa creada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error(
                $"{MensajeErrorAutorizacion} al guardar venta completa",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                MensajeErrorGuardarVentaCompleta,
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al guardar venta completa");
        }
    }

    /// <summary>
    /// Actualiza una venta completa con actualización parcial
    /// Solo se actualizan los campos que vengan en el request (no null)
    /// Los campos que no vengan se mantienen como están en la base de datos
    /// </summary>
    [HttpPut("ventas/{idVenta}")]
    [ProducesResponseType(typeof(RespuestaApi<GuardarVentaCompletaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ActualizarVentaCompleta(
        Guid idVenta,
        [FromBody] ActualizarVentaCompletaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Actualización parcial de venta completa", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ActualizarVentaCompleta" },
                { "IdVentas", idVenta.ToString() }
            });

            // Usar el IdVentas de la ruta (no requiere que venga en el body)
            request.IdVentas = idVenta;

            // Obtener del token JWT (temporalmente permite valor por defecto en desarrollo)
            var idCompania = User.ObtenerIdCompania() 
                ?? GuidDefaultDesarrollo; // Valor por defecto para desarrollo
            var usuarioAuditoria = User.Identity?.Name ?? UsuarioSistema;

            var resultado = await _actualizarVentaCompletaCasoDeUso.EjecutarAsync(
                request,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest(MensajeErrorActualizarVentaCompleta, resultado.Errores);
            }

            // Para PUT, siempre retornar 200 OK
            return this.Ok(resultado.Valor, "Venta completa actualizada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error(
                $"{MensajeErrorAutorizacion} al actualizar venta completa",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al actualizar venta completa",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, MensajeErrorActualizarVentaCompleta);
        }
    }

    /// <summary>
    /// Renueva una venta (crea una copia con IdVentasPadre)
    /// Copia todas las condiciones de la venta original, métodos de pago e inmuebles
    /// Los documentos NO se copian porque es un nuevo contrato
    /// </summary>
    [HttpPost("ventas/renovar")]
    [ProducesResponseType(typeof(RespuestaApi<GuardarVentaCompletaResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RenovarVenta(
        [FromBody] RenovarVentaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Renovación de venta", new Dictionary<string, string>
            {
                { ClaveLogAccion, "RenovarVenta" },
                { "IdVentasPadre", request.IdVentasPadre.ToString() }
            });

            // Obtener del token JWT (temporalmente permite valor por defecto en desarrollo)
            var idCompania = User.ObtenerIdCompania() 
                ?? GuidDefaultDesarrollo; // Valor por defecto para desarrollo
            var usuarioAuditoria = User.Identity?.Name ?? UsuarioSistema;

            var resultado = await _renovarVentaCasoDeUso.EjecutarAsync(
                request,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                // Verificar si es un error de "no encontrado"
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Venta no encontrada", resultado.Errores);
                }
                return this.BadRequest("Error al renovar venta", resultado.Errores);
            }

            // Para POST, siempre retornar 201 Created
            return this.Created(resultado.Valor, "Renovación creada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error(
                $"{MensajeErrorAutorizacion} al renovar venta",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al renovar venta",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al renovar venta");
        }
    }

    /// <summary>
    /// Consulta ventas completas con todas sus relaciones (metodosPago, documentos, inmueble)
    /// Los filtros se envían en el body (JSON) y la paginación en query parameters
    /// </summary>
    [HttpPost("ventas/consultar")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<VentaCompletaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<VentaCompletaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarVentas(
        [FromBody] ConsultarVentasCompletasRequest? request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de ventas completas", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ConsultarVentas" },
                { "Paginada", (pagina.HasValue && tamanoPagina.HasValue).ToString() }
            });

            // Obtener IdCompania del token JWT (temporalmente permite valor por defecto en desarrollo)
            var idCompania = User.ObtenerIdCompania() 
                ?? GuidDefaultDesarrollo; // Valor por defecto para desarrollo

            // Si el request es null o no tiene IdCompania válido, crear/actualizar uno con el IdCompania del token
            if (request == null)
            {
                request = new ConsultarVentasCompletasRequest(
                    IdCompania: idCompania);
            }
            else if (request.IdCompania == Guid.Empty)
            {
                // Si el request viene pero sin IdCompania válido, usar el del token manteniendo los demás filtros
                request = new ConsultarVentasCompletasRequest(
                    IdCompania: idCompania,
                    IdVentas: request.IdVentas,
                    IdInterviniente: request.IdInterviniente,
                    NumeroIdentificacion: request.NumeroIdentificacion,
                    IdClienteTipoContratante: request.IdClienteTipoContratante,
                    IdClienteTipoTitular: request.IdClienteTipoTitular,
                    IdCatEtapa: request.IdCatEtapa,
                    IdCatEstado: request.IdCatEstado,
                    IdCatTipoVenta: request.IdCatTipoVenta,
                    IdVendedor: request.IdVendedor,
                    IdGrupoProducto: request.IdGrupoProducto,
                    IdProducto: request.IdProducto,
                    IdPlan: request.IdPlan,
                    MontoMinimo: request.MontoMinimo,
                    MontoMaximo: request.MontoMaximo,
                    FechaCreacionDesde: request.FechaCreacionDesde,
                    FechaCreacionHasta: request.FechaCreacionHasta,
                    IdCatTipoMetodoPago: request.IdCatTipoMetodoPago,
                    IdCatTipoDocumento: request.IdCatTipoDocumento,
                    IdCatEstadoDocumento: request.IdCatEstadoDocumento,
                    NumeroCertificado: request.NumeroCertificado,
                    IdGeneradoPorUsuario: request.IdGeneradoPorUsuario,
                    FechaGeneracionDesde: request.FechaGeneracionDesde,
                    FechaGeneracionHasta: request.FechaGeneracionHasta,
                    IdCatTipoBien: request.IdCatTipoBien,
                    IdCatProvincia: request.IdCatProvincia,
                    IdCatCiudad: request.IdCatCiudad,
                    Sector: request.Sector,
                    CumpleValidaciones: request.CumpleValidaciones);
            }

            var respuestaRepositorio = await _consultarVentasCompletasCasoDeUso.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(respuestaRepositorio, "Consulta completada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error(
                $"{MensajeErrorAutorizacion} al consultar ventas completas",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar ventas completas",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, MensajeErrorConsultarVentasCompletas);
        }
    }

    /// <summary>
    /// Exporta ventas a Excel con filtros aplicados
    /// </summary>
    /// <param name="request">Filtros de búsqueda (mismos que ConsultarVentas)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Archivo Excel con las ventas filtradas</returns>
    [HttpPost("ventas/exportar")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarVentas(
        [FromBody] ConsultarVentasCompletasRequest? request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Exportación de ventas a Excel", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ExportarVentas" }
            });

            // Obtener IdCompania del token JWT (temporalmente permite valor por defecto en desarrollo)
            var idCompania = User.ObtenerIdCompania() 
                ?? GuidDefaultDesarrollo; // Valor por defecto para desarrollo

            // Si el request es null o no tiene IdCompania válido, crear/actualizar uno con el IdCompania del token
            if (request == null)
            {
                request = new ConsultarVentasCompletasRequest(
                    IdCompania: idCompania);
            }
            else if (request.IdCompania == Guid.Empty)
            {
                // Si el request viene pero sin IdCompania válido, usar el del token manteniendo los demás filtros
                request = new ConsultarVentasCompletasRequest(
                    IdCompania: idCompania,
                    IdVentas: request.IdVentas,
                    IdInterviniente: request.IdInterviniente,
                    NumeroIdentificacion: request.NumeroIdentificacion,
                    IdClienteTipoContratante: request.IdClienteTipoContratante,
                    IdClienteTipoTitular: request.IdClienteTipoTitular,
                    IdCatEtapa: request.IdCatEtapa,
                    IdCatEstado: request.IdCatEstado,
                    IdCatTipoVenta: request.IdCatTipoVenta,
                    IdVendedor: request.IdVendedor,
                    IdGrupoProducto: request.IdGrupoProducto,
                    IdProducto: request.IdProducto,
                    IdPlan: request.IdPlan,
                    MontoMinimo: request.MontoMinimo,
                    MontoMaximo: request.MontoMaximo,
                    FechaCreacionDesde: request.FechaCreacionDesde,
                    FechaCreacionHasta: request.FechaCreacionHasta,
                    IdCatTipoMetodoPago: request.IdCatTipoMetodoPago,
                    IdCatTipoDocumento: request.IdCatTipoDocumento,
                    IdCatEstadoDocumento: request.IdCatEstadoDocumento,
                    NumeroCertificado: request.NumeroCertificado,
                    IdGeneradoPorUsuario: request.IdGeneradoPorUsuario,
                    FechaGeneracionDesde: request.FechaGeneracionDesde,
                    FechaGeneracionHasta: request.FechaGeneracionHasta,
                    IdCatTipoBien: request.IdCatTipoBien,
                    IdCatProvincia: request.IdCatProvincia,
                    IdCatCiudad: request.IdCatCiudad,
                    Sector: request.Sector,
                    CumpleValidaciones: request.CumpleValidaciones);
            }

            // Consultar todas las ventas sin paginación para exportar
            var respuestaRepositorio = await _consultarVentasCompletasCasoDeUso.EjecutarAsync(
                request,
                pagina: null,
                tamanoPagina: null,
                cancellationToken);

            var ventas = respuestaRepositorio.Datos ?? new List<VentaCompletaDto>();

            if (ventas.Count == 0)
            {
                _loggerEventGrid.Info("No se encontraron ventas para exportar", new Dictionary<string, string>
                {
                    { ClaveLogAccion, "ExportarVentas" },
                    { "Error", "No hay datos" }
                });
                return this.BadRequest("No se encontraron ventas para exportar", "No hay datos");
            }

            // Generar archivo Excel
            var excelBytes = _excelExportService.ExportarVentas(ventas);

            // Generar nombre de archivo con fecha y hora
            var nombreArchivo = $"Ventas_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            _loggerEventGrid.Info("Exportación completada", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ExportarVentas" },
                { "CantidadVentas", ventas.Count.ToString() }
            });

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombreArchivo);
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error(
                $"{MensajeErrorAutorizacion} al exportar ventas",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al exportar ventas a Excel",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al exportar ventas a Excel");
        }
    }

    /// <summary>
    /// Agrega un nuevo método de pago a una venta existente
    /// Puede ser tarjeta de crédito o cuenta bancaria
    /// </summary>
    [HttpPost("ventas/{idVenta}/metodos-pago")]
    [ProducesResponseType(typeof(RespuestaApi<AgregarMetodoPagoResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AgregarMetodoPago(
        Guid idVenta,
        [FromBody] AgregarMetodoPagoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Agregando método de pago a venta", new Dictionary<string, string>
            {
                { ClaveLogAccion, "AgregarMetodoPago" },
                { "IdVentas", idVenta.ToString() },
                { "IdCatTipoMetodoPago", request.IdCatTipoMetodoPago.ToString() }
            });

            // Validar que IdVentas del request coincida con el de la ruta
            if (request.IdVentas != idVenta)
            {
                return this.BadRequest("El IdVentas de la ruta no coincide con el del body");
            }

            // Obtener usuario de auditoría
            var usuarioAuditoria = User.Identity?.Name ?? UsuarioSistema;

            // Actualizar el request con el usuario de auditoría
            var requestConUsuario = request with { UsuarioCreacion = usuarioAuditoria };

            var resultado = await _agregarMetodoPagoCasoDeUso.EjecutarAsync(
                requestConUsuario,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al agregar método de pago", resultado.Errores);
            }

            return this.Created(resultado.Valor, "Método de pago agregado exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al agregar método de pago",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al agregar método de pago");
        }
    }
}
