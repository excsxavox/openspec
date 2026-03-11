using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Controlador para el resumen de incentivos orquestado (API + Motor de Reglas).
/// </summary>
[ApiController]
[Route("api/ventas/v1/incentivos")]
[Produces("application/json")]
public class IncentivosControlador : ControllerBase
{
    private readonly IObtenerResumenIncentivosOrquestadoCasoDeUso _obtenerResumenOrquestadoCasoDeUso;
    private readonly ILoggerPort _loggerPort;

    /// <summary>
    /// Constructor del controlador de incentivos
    /// </summary>
    public IncentivosControlador(
        IObtenerResumenIncentivosOrquestadoCasoDeUso obtenerResumenOrquestadoCasoDeUso,
        ILoggerPort loggerPort)
    {
        _obtenerResumenOrquestadoCasoDeUso = obtenerResumenOrquestadoCasoDeUso
            ?? throw new ArgumentNullException(nameof(obtenerResumenOrquestadoCasoDeUso));
        _loggerPort = loggerPort ?? throw new ArgumentNullException(nameof(loggerPort));
    }

    /// <summary>
    /// Obtiene el resumen de incentivos orquestado (parametrización, API de datos y motor de reglas).
    /// </summary>
    /// <param name="request">Usuario, perfil, fecha, compañía y código de incentivo</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de registros con datos de la API y resultado del motor de reglas (ej. incentivo)</returns>
    [HttpPost("resumen-orquestado")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(IReadOnlyList<IReadOnlyDictionary<string, object?>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerResumenOrquestado(
        [FromBody] ResumenIncentivosOrquestadoRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request == null)
        {
            return BadRequest();
        }

        try
        {
            var resultado = await _obtenerResumenOrquestadoCasoDeUso
                .EjecutarAsync(request, cancellationToken)
                .ConfigureAwait(false);
            return Ok(resultado);
        }
        catch (EntidadNoEncontradaException ex)
        {
            _loggerPort.Error("Incentivo no encontrado en resumen orquestado", ex);
            return NotFound(ex.Message);
        }
        catch (ErrorOperacionException ex)
        {
            _loggerPort.Error("Error de operación en resumen orquestado de incentivos", ex);
            return StatusCode(StatusCodes.Status502BadGateway, ex.Message);
        }
    }
}
