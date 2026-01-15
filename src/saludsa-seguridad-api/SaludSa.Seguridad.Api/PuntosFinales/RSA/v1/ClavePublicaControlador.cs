using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Infraestructura.Servicios;

namespace SaludSa.Seguridad.Api.PuntosFinales.RSA.v1;

/// <summary>
/// Controlador para obtener la clave pública RSA para cifrado en el frontend
/// </summary>
[ApiController]
[Route("api/seguridad/v1/rsa")]
[Produces("application/json")]
public class ClavePublicaControlador : ControllerBase
{
    private readonly IServicioCifradoRSA _servicioCifradoRSA;
    private readonly ILogger<ClavePublicaControlador> _logger;

    public ClavePublicaControlador(
        IServicioCifradoRSA servicioCifradoRSA,
        ILogger<ClavePublicaControlador> logger)
    {
        _servicioCifradoRSA = servicioCifradoRSA ?? throw new ArgumentNullException(nameof(servicioCifradoRSA));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Obtiene la clave pública RSA para cifrar datos sensibles en el frontend
    /// </summary>
    /// <returns>Clave pública RSA en formato PEM</returns>
    [HttpGet("clave-publica")]
    [ProducesResponseType(typeof(RespuestaApi<ClavePublicaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerClavePublica()
    {
        try
        {
            _logger.LogInformation("Solicitud de clave pública RSA recibida");

            var clavePublica = await _servicioCifradoRSA.ObtenerClavePublicaAsync();

            var response = new ClavePublicaResponse
            {
                ClavePublica = clavePublica,
                Formato = "PEM",
                Algoritmo = "RSA",
                TamanoClave = 2048
            };

            _logger.LogInformation("Clave pública RSA entregada exitosamente");

            return this.Ok(response, "Clave pública obtenida exitosamente");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener clave pública RSA");
            return this.ErrorDesdeExcepcion(ex, "Error al obtener clave pública");
        }
    }
}

/// <summary>
/// Respuesta con la clave pública RSA
/// </summary>
public record ClavePublicaResponse
{
    public string ClavePublica { get; init; } = string.Empty;
    public string Formato { get; init; } = string.Empty;
    public string Algoritmo { get; init; } = string.Empty;
    public int TamanoClave { get; init; }
}
