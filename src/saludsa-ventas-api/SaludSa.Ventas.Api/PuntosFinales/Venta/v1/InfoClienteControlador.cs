using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para consultar información completa del cliente
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class InfoClienteControlador : ControllerBase
{
    private readonly ILoggerPort _loggerEventGrid;
    private readonly ConsultarInfoClienteCasoDeUso _consultarInfoClienteCasoDeUso;

    public InfoClienteControlador(
        ILoggerPort loggerEventGrid,
        ConsultarInfoClienteCasoDeUso consultarInfoClienteCasoDeUso)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _consultarInfoClienteCasoDeUso = consultarInfoClienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarInfoClienteCasoDeUso));
    }

    /// <summary>
    /// Obtiene información completa del cliente incluyendo datos generales, contactos, direcciones y datos por sponsor
    /// </summary>
    /// <param name="numeroIdentificacion">Número de identificación del cliente (opcional)</param>
    /// <param name="idCliente">ID del cliente (opcional, alternativa a numeroIdentificacion)</param>
    /// <param name="incluirOpcionesSelects">Incluir opciones de selects (catálogos) en la respuesta (default: true)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Información completa del cliente</returns>
    [HttpGet("info-cliente")]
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
                { "Accion", "ObtenerInfoCliente" },
                { "NumeroIdentificacion", numeroIdentificacion ?? "null" },
                { "IdCliente", idCliente?.ToString() ?? "null" },
                { "IncluirOpcionesSelects", incluirOpcionesSelects.ToString() }
            });

            // Validar que al menos uno de los parámetros esté presente
            if (string.IsNullOrWhiteSpace(numeroIdentificacion) && !idCliente.HasValue)
            {
                return this.BadRequest("Debe proporcionar numeroIdentificacion o idCliente");
            }

            var request = new ConsultarInfoClienteRequest
            {
                NumeroIdentificacion = numeroIdentificacion,
                IdCliente = idCliente,
                IncluirOpcionesSelects = incluirOpcionesSelects
            };

            var respuesta = await _consultarInfoClienteCasoDeUso.EjecutarAsync(request, cancellationToken);

            return this.Ok(respuesta, "Información del cliente obtenida exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener información del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { "NumeroIdentificacion", numeroIdentificacion ?? "null" },
                    { "IdCliente", idCliente?.ToString() ?? "null" },
                    { "Mensaje", ex.Message }
                });

            return this.ErrorDesdeExcepcion(ex, "Error al obtener información del cliente");
        }
    }
}
