using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para consultar actividad reciente de clientes o vendedores
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class ActividadRecienteControlador : ControllerBase
{
    private static readonly Guid GuidDefaultDesarrollo = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly ILoggerPort _loggerEventGrid;
    private readonly ConsultarActividadRecienteCasoDeUso _consultarActividadRecienteCasoDeUso;

    public ActividadRecienteControlador(
        ILoggerPort loggerEventGrid,
        ConsultarActividadRecienteCasoDeUso consultarActividadRecienteCasoDeUso)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _consultarActividadRecienteCasoDeUso = consultarActividadRecienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarActividadRecienteCasoDeUso));
    }

    /// <summary>
    /// Obtiene la actividad reciente de un cliente o vendedor
    /// </summary>
    /// <param name="idCliente">ID del cliente (opcional, para consultar actividad del cliente)</param>
    /// <param name="idVendedor">ID del vendedor (opcional, para consultar actividad del vendedor)</param>
    /// <param name="limite">Cantidad máxima de registros a retornar (default: 10)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de actividades recientes</returns>
    [HttpGet("actividad-reciente")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarActividadRecienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerActividadReciente(
        [FromQuery] Guid? idCliente = null,
        [FromQuery] Guid? idVendedor = null,
        [FromQuery] int limite = 10,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de actividad reciente", new Dictionary<string, string>
            {
                { "Accion", "ObtenerActividadReciente" },
                { "IdCliente", idCliente?.ToString() ?? "null" },
                { "IdVendedor", idVendedor?.ToString() ?? "null" },
                { "Limite", limite.ToString() }
            });

            // Validar que al menos uno de los parámetros esté presente
            if (!idCliente.HasValue && !idVendedor.HasValue)
            {
                // Si no se proporciona ninguno, intentar obtener el ID del usuario del token JWT
                try
                {
                    var idUsuarioGuid = User.ObtenerIdUsuario();
                    idVendedor = idUsuarioGuid;
                }
                catch
                {
                    // Para desarrollo sin JWT, usar un GUID por defecto
                    idVendedor = GuidDefaultDesarrollo;
                }
            }

            // Validar límite
            if (limite <= 0 || limite > 100)
            {
                return this.BadRequest("El límite debe estar entre 1 y 100");
            }

            var request = new ConsultarActividadRecienteRequest
            {
                IdCliente = idCliente,
                IdVendedor = idVendedor,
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
                    { "IdCliente", idCliente?.ToString() ?? "null" },
                    { "IdVendedor", idVendedor?.ToString() ?? "null" },
                    { "Mensaje", ex.Message }
                });

            return this.ErrorDesdeExcepcion(ex, "Error al obtener actividad reciente");
        }
    }
}
