using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.Cliente.v1;

/// <summary>
/// Controlador para gestión de métodos de pago por cliente
/// </summary>
[ApiController]
[Route("api/ventas/v1/clientes/metodos-pago")]
[Produces("application/json")]
public class MetodosPagoControlador : ControllerBase
{
    private const string ClaveLogMensaje = "Mensaje";
    
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAgregarMetodoPagoClienteCasoDeUso _agregarMetodoPagoClienteCasoDeUso;
    private readonly IActualizarMetodoPagoClienteCasoDeUso _actualizarMetodoPagoClienteCasoDeUso;
    private readonly IConsultarMetodosPagoClienteCasoDeUso _consultarMetodosPagoClienteCasoDeUso;
    private readonly IObtenerMetodosPagoPorCedulaCasoDeUso _obtenerMetodosPagoPorCedulaCasoDeUso;

    public MetodosPagoControlador(
        ILoggerPort loggerEventGrid,
        IAgregarMetodoPagoClienteCasoDeUso agregarMetodoPagoClienteCasoDeUso,
        IActualizarMetodoPagoClienteCasoDeUso actualizarMetodoPagoClienteCasoDeUso,
        IConsultarMetodosPagoClienteCasoDeUso consultarMetodosPagoClienteCasoDeUso,
        IObtenerMetodosPagoPorCedulaCasoDeUso obtenerMetodosPagoPorCedulaCasoDeUso)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _agregarMetodoPagoClienteCasoDeUso = agregarMetodoPagoClienteCasoDeUso ?? throw new ArgumentNullException(nameof(agregarMetodoPagoClienteCasoDeUso));
        _actualizarMetodoPagoClienteCasoDeUso = actualizarMetodoPagoClienteCasoDeUso ?? throw new ArgumentNullException(nameof(actualizarMetodoPagoClienteCasoDeUso));
        _consultarMetodosPagoClienteCasoDeUso = consultarMetodosPagoClienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarMetodosPagoClienteCasoDeUso));
        _obtenerMetodosPagoPorCedulaCasoDeUso = obtenerMetodosPagoPorCedulaCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerMetodosPagoPorCedulaCasoDeUso));
    }

    /// <summary>
    /// Crea un nuevo método de pago para un cliente
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(RespuestaApi<AgregarMetodoPagoClienteResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearMetodoPago(
        [FromBody] AgregarMetodoPagoClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Creación de método de pago para cliente", new Dictionary<string, string>
            {
                { "Accion", "CrearMetodoPagoCliente" },
                { "IdClientes", request.IdClientes.ToString() }
            });

            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            // Asignar usuario de creación
            var requestConUsuario = request with { UsuarioCreacion = usuarioAuditoria };

            var resultado = await _agregarMetodoPagoClienteCasoDeUso.EjecutarAsync(
                requestConUsuario,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al crear método de pago", resultado.Errores);
            }

            return this.Created(resultado.Valor, "Método de pago creado exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al crear método de pago para cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al crear método de pago para cliente");
        }
    }

    /// <summary>
    /// Actualiza un método de pago existente de un cliente
    /// </summary>
    [HttpPut("{idMetodosPago}")]
    [ProducesResponseType(typeof(RespuestaApi<ActualizarMetodoPagoClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ActualizarMetodoPago(
        [FromRoute] Guid idMetodosPago,
        [FromBody] ActualizarMetodoPagoClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Actualización de método de pago para cliente", new Dictionary<string, string>
            {
                { "Accion", "ActualizarMetodoPagoCliente" },
                { "IdMetodosPago", idMetodosPago.ToString() },
                { "IdClientes", request.IdClientes.ToString() }
            });

            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            // Asegurar que el ID de la ruta coincida con el del body
            var requestConId = request with { IdMetodosPago = idMetodosPago };

            var resultado = await _actualizarMetodoPagoClienteCasoDeUso.EjecutarAsync(
                requestConId,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Método de pago no encontrado", resultado.Errores);
                }
                return this.BadRequest("Error al actualizar método de pago", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Método de pago actualizado exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al actualizar método de pago para cliente", ex);
            _loggerEventGrid.Error(
                "Error al actualizar método de pago para cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al actualizar método de pago para cliente");
        }
    }

    /// <summary>
    /// Consulta métodos de pago de clientes con filtros opcionales
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarMetodosPagoClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarMetodosPago(
        [FromQuery] Guid? idClientes,
        [FromQuery] string? idCatTipoMetodoPago,
        [FromQuery] bool? activo,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ConsultarMetodosPagoClienteRequest
            {
                IdClientes = idClientes,
                IdCatTipoMetodoPago = idCatTipoMetodoPago,
                Activo = activo
            };

            var resultado = await _consultarMetodosPagoClienteCasoDeUso.EjecutarAsync(
                request,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al consultar métodos de pago", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Consulta realizada exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar métodos de pago de cliente", ex);
            _loggerEventGrid.Error(
                "Error al consultar métodos de pago de cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al consultar métodos de pago de cliente");
        }
    }

    /// <summary>
    /// Obtiene los métodos de pago de un cliente por número de identificación (cédula) filtrados por compañía.
    /// </summary>
    [HttpGet("por-cedula")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarMetodosPagoClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerMetodosPagoPorCedula(
        [FromQuery] string numeroIdentificacion,
        [FromQuery] Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de métodos de pago por cédula y compañía", new Dictionary<string, string>
            {
                { "Accion", "ObtenerMetodosPagoPorCedula" },
                { "NumeroIdentificacion", numeroIdentificacion },
                { "IdCompania", idCompania.ToString() }
            });

            var request = new ObtenerMetodosPagoPorCedulaRequest(numeroIdentificacion, idCompania);
            var resultado = await _obtenerMetodosPagoPorCedulaCasoDeUso.EjecutarAsync(
                request,
                cancellationToken);

            if (resultado.EsFallido)
            {
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Cliente o métodos de pago no encontrados", resultado.Errores);
                }
                return this.BadRequest("Error al obtener métodos de pago", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Métodos de pago obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener métodos de pago por cédula", ex);
            _loggerEventGrid.Error(
                "Error al obtener métodos de pago por cédula",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener métodos de pago por cédula");
        }
    }
}
