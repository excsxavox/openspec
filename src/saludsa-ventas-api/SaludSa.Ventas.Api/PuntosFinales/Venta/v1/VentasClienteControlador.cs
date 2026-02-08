using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para operaciones de ventas relacionadas con clientes
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class VentasClienteControlador : ControllerBase
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogAccion = "Accion";
    private const string UsuarioSistema = "sistema";
    private static readonly Guid GuidDefaultDesarrollo = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly ILoggerPort _loggerEventGrid;
    private readonly CrearVentaConClienteCasoDeUso _crearVentaConClienteCasoDeUso;
    private readonly ObtenerClientePorCedulaCasoDeUso _obtenerClientePorCedulaCasoDeUso;
    private readonly ICambiarPlanCasoDeUso _cambiarPlanCasoDeUso;

    public VentasClienteControlador(
        ILoggerPort loggerEventGrid,
        CrearVentaConClienteCasoDeUso crearVentaConClienteCasoDeUso,
        ObtenerClientePorCedulaCasoDeUso obtenerClientePorCedulaCasoDeUso,
        ICambiarPlanCasoDeUso cambiarPlanCasoDeUso)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _crearVentaConClienteCasoDeUso = crearVentaConClienteCasoDeUso ?? throw new ArgumentNullException(nameof(crearVentaConClienteCasoDeUso));
        _obtenerClientePorCedulaCasoDeUso = obtenerClientePorCedulaCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerClientePorCedulaCasoDeUso));
        _cambiarPlanCasoDeUso = cambiarPlanCasoDeUso ?? throw new ArgumentNullException(nameof(cambiarPlanCasoDeUso));
    }

    /// <summary>
    /// Obtiene el ID de compañía y usuario de auditoría del token JWT
    /// </summary>
    /// <param name="accion">Nombre de la acción para logging</param>
    /// <returns>Tupla con idCompania y usuarioAuditoria</returns>
    private (Guid IdCompania, string UsuarioAuditoria) ObtenerDatosAutenticacion(string accion)
    {
        var idCompania = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;

        // Obtener ID del usuario desde el token JWT enviado por el frontend
        string usuarioAuditoria;
        try
        {
            var idUsuario = User.ObtenerIdUsuario();
            usuarioAuditoria = idUsuario.ToString();

            _loggerEventGrid.Info($"Usuario obtenido del token JWT para {accion}", new Dictionary<string, string>
            {
                { "IdUsuario", usuarioAuditoria },
                { "IdCompania", idCompania.ToString() },
                { "EstaAutenticado", (User.Identity?.IsAuthenticated ?? false).ToString() }
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            // Log detallado para diagnosticar el problema
            var claimsDisponibles = User.Claims.Select(c => $"{c.Type}={c.Value}").ToList();
            _loggerEventGrid.Warning($"No se pudo obtener ID del usuario del token para {accion}", new Dictionary<string, string>
            {
                { "Error", ex.Message },
                { "ClaimsDisponibles", string.Join("; ", claimsDisponibles) },
                { "CantidadClaims", claimsDisponibles.Count.ToString() },
                { "EstaAutenticado", (User.Identity?.IsAuthenticated ?? false).ToString() }
            });

            // Si no se puede obtener el ID del usuario del token, usar valor por defecto
            usuarioAuditoria = UsuarioSistema;
        }

        return (idCompania, usuarioAuditoria);
    }

    /// <summary>
    /// Crea contratante, titular, facturación y opcionalmente una venta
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
                { "Empresa", (request.Empresa != null).ToString() },
                { "Titular", (request.Titular != null).ToString() },
                { "Facturacion", (request.Facturacion != null).ToString() },
                { "Venta", (request.Venta != null).ToString() }
            });

            var (idCompania, usuarioAuditoria) = ObtenerDatosAutenticacion("CrearVentaConCliente");

            var resultado = await _crearVentaConClienteCasoDeUso.EjecutarAsync(
                request, idCompania, usuarioAuditoria, cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al procesar solicitud", resultado.Errores);
            }

            var response = resultado.Valor!;
            return response.Venta != null
                ? this.Created(response, response.Mensaje)
                : this.Ok(response, response.Mensaje);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al crear cliente con venta", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.ErrorDesdeExcepcion(ex, "Error al procesar solicitud");
        }
    }

    /// <summary>
    /// Cambia el plan de una venta cancelando la venta actual y creando una nueva venta
    /// </summary>
    [HttpPost("cambiar-plan")]
    [ProducesResponseType(typeof(RespuestaApi<CambiarPlanResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<CambiarPlanResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CambiarPlan(
        [FromBody] CambiarPlanRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Cambio de plan de venta", new Dictionary<string, string>
            {
                { ClaveLogAccion, "CambiarPlan" },
                { "IdVentaActual", request.IdVentaActual.ToString() },
                { "Contratante", (request.DatosNuevaVenta.Contratante != null).ToString() },
                { "Empresa", (request.DatosNuevaVenta.Empresa != null).ToString() },
                { "Titular", (request.DatosNuevaVenta.Titular != null).ToString() },
                { "Facturacion", (request.DatosNuevaVenta.Facturacion != null).ToString() },
                { "Venta", (request.DatosNuevaVenta.Venta != null).ToString() }
            });

            var (idCompania, usuarioAuditoria) = ObtenerDatosAutenticacion("CambiarPlan");

            var resultado = await _cambiarPlanCasoDeUso.EjecutarAsync(
                request, idCompania, usuarioAuditoria, cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al cambiar plan de venta", resultado.Errores);
            }

            var response = resultado.Valor!;
            return response.NuevaVenta.Venta != null
                ? this.Created(response, response.Mensaje)
                : this.Ok(response, response.Mensaje);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al cambiar plan de venta", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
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

            var idCompania = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;

            var resultado = await _obtenerClientePorCedulaCasoDeUso.EjecutarAsync(
                numeroIdentificacion, idCompania, cancellationToken);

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
            _loggerEventGrid.Error("Error al obtener cliente por cédula", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener cliente");
        }
    }
}
