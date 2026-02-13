using Microsoft.AspNetCore.Mvc;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Api.PuntosFinales.ConexionExterna.v1;

/// <summary>
/// Controlador que actúa como proxy genérico para llamar a endpoints externos.
/// Recibe la solicitud, la reenvía al URL indicado y devuelve la respuesta sin modificar.
/// </summary>
[ApiController]
[Route("api/conexion-externa/v1")]
[Produces("application/json")]
public class ConexionExternaControlador : ControllerBase
{
    private readonly IEjecutarLlamadaExternaCasoDeUso _ejecutarLlamadaExternaCasoDeUso;

    /// <summary>
    /// Inicializa el controlador con el caso de uso de llamadas externas.
    /// </summary>
    /// <param name="ejecutarLlamadaExternaCasoDeUso">Caso de uso para ejecutar llamadas HTTP externas.</param>
    public ConexionExternaControlador(IEjecutarLlamadaExternaCasoDeUso ejecutarLlamadaExternaCasoDeUso)
    {
        _ejecutarLlamadaExternaCasoDeUso = ejecutarLlamadaExternaCasoDeUso ??
            throw new ArgumentNullException(nameof(ejecutarLlamadaExternaCasoDeUso));
    }

    /// <summary>
    /// Ejecuta una llamada al endpoint externo especificado y devuelve la respuesta tal cual.
    /// Soporta GET, POST, PUT, DELETE, PATCH, HEAD, OPTIONS.
    /// </summary>
    /// <param name="request">Solicitud con URL, método HTTP, encabezados opcionales y cuerpo.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta del endpoint externo (mismo código de estado, encabezados y contenido).</returns>
    /// <response code="200">Respuesta exitosa del servicio externo (código real varía según el endpoint).</response>
    /// <response code="400">URL inválida o parámetros incorrectos.</response>
    /// <response code="502">Error al conectar con el servicio externo.</response>
    [HttpPost("llamar")]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemaValidacion), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemaError), StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> LlamarEndpointExterno(
        [FromBody] LlamadaExternaRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request == null)
        {
            return BadRequest(new ProblemaValidacion("El cuerpo de la solicitud es requerido."));
        }

        if (string.IsNullOrWhiteSpace(request.Url))
        {
            return BadRequest(new ProblemaValidacion("La propiedad 'url' es requerida."));
        }

        if (!Uri.TryCreate(request.Url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return BadRequest(new ProblemaValidacion(
                "La URL debe ser absoluta con protocolo http o https."));
        }

        try
        {
            var respuesta = await _ejecutarLlamadaExternaCasoDeUso.EjecutarAsync(request, cancellationToken);

            foreach (var (nombre, valor) in respuesta.Encabezados)
            {
                if (!EsEncabezadoHopByHop(nombre) && !EsEncabezadoContenido(nombre))
                {
                    Response.Headers.Append(nombre, valor);
                }
            }

            Response.StatusCode = respuesta.CodigoEstado;
            var tipoContenido = respuesta.TipoContenido ?? "application/octet-stream";
            return File(respuesta.Contenido, tipoContenido);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ProblemaValidacion(ex.Message));
        }
        catch (HttpRequestException ex)
        {
            return StatusCode(StatusCodes.Status502BadGateway,
                new ProblemaError("Error al conectar con el servicio externo.", ex.Message));
        }
        catch (TaskCanceledException)
        {
            return StatusCode(StatusCodes.Status504GatewayTimeout,
                new ProblemaError("Timeout", "La solicitud al servicio externo tardó demasiado."));
        }
    }

    private static bool EsEncabezadoHopByHop(string nombre)
    {
        var excluidos = new[] { "Connection", "Transfer-Encoding", "Keep-Alive", "Upgrade" };
        return excluidos.Contains(nombre, StringComparer.OrdinalIgnoreCase);
    }

    private static bool EsEncabezadoContenido(string nombre)
    {
        return string.Equals(nombre, "Content-Type", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(nombre, "Content-Length", StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// DTO para errores de validación.
/// </summary>
public record ProblemaValidacion(string Mensaje);

/// <summary>
/// DTO para errores de conexión.
/// </summary>
public record ProblemaError(string Error, string Detalle);
