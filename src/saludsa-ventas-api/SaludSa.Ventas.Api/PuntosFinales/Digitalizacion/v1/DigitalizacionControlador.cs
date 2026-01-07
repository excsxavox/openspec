using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.Digitalizacion.v1;

/// <summary>
/// Controlador para gestión de digitalización de certificados
/// </summary>
[ApiController]
[Route("api/ventas/v1/digitalizacion")]
public class DigitalizacionControlador : ControllerBase
{
    private readonly ICargarCertificadoFirmadoCasoDeUso _cargarCertificadoCasoDeUso;
    private readonly ILogger<DigitalizacionControlador> _logger;

    public DigitalizacionControlador(
        ICargarCertificadoFirmadoCasoDeUso cargarCertificadoCasoDeUso,
        ILogger<DigitalizacionControlador> logger)
    {
        _cargarCertificadoCasoDeUso = cargarCertificadoCasoDeUso;
        _logger = logger;
    }

    /// <summary>
    /// Carga un archivo de certificado firmado por el cliente
    /// </summary>
    /// <param name="request">Request con el archivo en base64 y los datos del certificado</param>
    /// <returns>Respuesta con información del archivo cargado</returns>
    [HttpPost("certificado/cargar")]
    [ProducesResponseType(typeof(RespuestaApi<CargarCertificadoFirmadoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi<object>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CargarCertificadoFirmado(
        [FromBody] Core.Digitalizacion.Aplicacion.Contratos.CargarCertificadoFirmadoRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            if (request == null)
            {
                return BadRequest(RespuestaApi.Error(400, "El request es requerido"));
            }

            if (string.IsNullOrWhiteSpace(request.ArchivoBase64))
            {
                return BadRequest(RespuestaApi.Error(400, "El archivo en base64 es requerido"));
            }

            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
            {
                return BadRequest(RespuestaApi.Error(400, "El nombre del archivo es requerido"));
            }

            // Obtener usuario y sponsor desde token JWT
            var idUsuario = User.ObtenerIdUsuario();
            var idCompaniaDelToken = User.ObtenerIdCompania();

            // Validar que el idSponsor del request coincida con el del token (si está disponible)
            if (idCompaniaDelToken.HasValue)
            {
                // TODO: Convertir Guid a long si es necesario, o ajustar según la estructura real
                // Por ahora, solo logueamos
                _logger.LogDebug(
                    "IdCompania del token: {IdCompaniaToken}, IdSponsor del request: {IdSponsor}",
                    idCompaniaDelToken.Value, request.IdSponsor);
            }

            // Convertir base64 a bytes
            byte[] archivoBytes;
            try
            {
                // Remover el prefijo "data:image/jpeg;base64," o similar si existe
                var base64String = request.ArchivoBase64;
                if (base64String.Contains(","))
                {
                    base64String = base64String.Substring(base64String.IndexOf(",") + 1);
                }
                archivoBytes = Convert.FromBase64String(base64String);
            }
            catch (FormatException)
            {
                return BadRequest(RespuestaApi.Error(400, "El archivo base64 no tiene un formato válido"));
            }

            if (archivoBytes.Length == 0)
            {
                return BadRequest(RespuestaApi.Error(400, "El archivo está vacío"));
            }

            _logger.LogInformation(
                "Solicitud de carga de certificado. IdCertificado: {IdCertificado}, IdVenta: {IdVenta}, IdSponsor: {IdSponsor}, Usuario: {Usuario}, Archivo: {NombreArchivo}, Tamaño: {Tamaño} bytes",
                request.IdCertificado, request.IdVenta, request.IdSponsor, idUsuario, request.NombreArchivo, archivoBytes.Length);

            // El caso de uso detecta automáticamente el contentType si no se proporciona
            var resultado = await _cargarCertificadoCasoDeUso.EjecutarAsync(
                request,
                idUsuario,
                cancellationToken);

            if (!resultado.EsExitoso)
            {
                _logger.LogWarning(
                    "Error al cargar certificado. IdCertificado: {IdCertificado}, Error: {Error}",
                    request.IdCertificado, resultado.Error);
                return BadRequest(RespuestaApi.Error(400, resultado.Error ?? "Error al cargar el certificado"));
            }

            return Ok(RespuestaApi.Exito(resultado.Valor!, "Certificado cargado exitosamente"));
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "Usuario no autenticado o token inválido");
            return Unauthorized(RespuestaApi.Error(401, "No autorizado", ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al cargar certificado firmado");
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                RespuestaApi.Error(500, "Error interno del servidor", ex.Message));
        }
    }
}

