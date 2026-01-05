using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Infraestructura.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.Certificado.v1;

[ApiController]
[Route("api/ventas/v1/certificado")]
public class CertificadoControlador : ControllerBase
{
    private readonly IGenerarCertificadoCasoDeUso _generarCertificadoCasoDeUso;
    private readonly IServicioPdf _servicioPdf;
    private readonly ILogger<CertificadoControlador> _logger;
    private readonly IConfiguration _configuration;

    public CertificadoControlador(
        IGenerarCertificadoCasoDeUso generarCertificadoCasoDeUso,
        IServicioPdf servicioPdf,
        ILogger<CertificadoControlador> logger,
        IConfiguration configuration)
    {
        _generarCertificadoCasoDeUso = generarCertificadoCasoDeUso;
        _servicioPdf = servicioPdf;
        _logger = logger;
        _configuration = configuration;
    }

    /// <summary>
    /// Genera un certificado con datos reales del cliente
    /// El formato de salida (HTML o PDF) se determina desde la configuración (appsettings.json)
    /// Si hay múltiples plantillas y se solicita PDF, cada plantilla será una página separada
    /// </summary>
    [HttpPost("generar")]
    [ProducesResponseType(typeof(GenerarCertificadoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GenerarCertificado(
        [FromBody] GenerarCertificadoRequest request,
        CancellationToken cancellationToken)
    {
        // Obtener formato siempre desde la configuración (sin valores hardcodeados)
        var formatoSalida = _configuration["Certificado:FormatoSalidaPorDefecto"];

        _logger.LogInformation(
            "Solicitud de generación de certificado para {Identificacion}, Formato: {Formato} (desde config: {DesdeConfig})",
            request.NumeroIdentificacion, 
            formatoSalida ?? "null",
            _configuration["Certificado:FormatoSalidaPorDefecto"] ?? "null");

        // 1. Generar certificado HTML usando el caso de uso existente
        var resultado = await _generarCertificadoCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (!resultado.EsExitoso)
        {
            _logger.LogWarning("Error al generar certificado: {Error}", resultado.Error);
            return BadRequest(new
            {
                esExitoso = false,
                mensaje = resultado.Error
            });
        }

        var certificadoGenerado = resultado.Valor;

        if (certificadoGenerado == null)
        {
            _logger.LogWarning("El certificado generado es null");
            return BadRequest(new
            {
                esExitoso = false,
                mensaje = "Error al generar el certificado"
            });
        }

        // 2. Si el formato solicitado es PDF, convertir HTML a PDF directamente
        if (formatoSalida?.ToLowerInvariant() == "pdf")
        {
            var plantillasHtml = certificadoGenerado.PlantillasHtml ?? new List<string>();
            
            if (plantillasHtml.Count == 0)
            {
                _logger.LogWarning("No hay plantillas HTML para convertir a PDF");
                return BadRequest(new
                {
                    esExitoso = false,
                    mensaje = "No se encontraron plantillas HTML para convertir a PDF"
                });
            }

            _logger.LogInformation(
                "Formato PDF solicitado. Convirtiendo {Total} plantilla(s) a PDF (cada una será una página separada)...",
                plantillasHtml.Count);

            try
            {
                // Usar fecha actual como fecha del certificado (puede modificarse según requerimientos)
                var fechaCertificado = DateTime.UtcNow;

                // Enviar TODAS las plantillas - el servicio PDF las procesará como páginas separadas
                // La fecha del certificado se usará dinámicamente en el footer
                // Las páginas [page] y [toPage] se calculan automáticamente por wkhtmltopdf
                var pdfBytes = await _servicioPdf.ConvertirHtmlAPdfAsync(
                    plantillasHtml, // Enviar todas las plantillas
                    opciones: null, // Usar las del appsettings.json
                    fechaCertificado: fechaCertificado, // Fecha dinámica del certificado
                    cancellationToken: cancellationToken);

                var nombreArchivo = $"certificado_{request.NumeroIdentificacion ?? "sin_identificacion"}_{DateTime.UtcNow:yyyyMMddHHmmss}.pdf";

                _logger.LogInformation(
                    "PDF generado exitosamente. Tamaño: {Tamaño} bytes, Total páginas: {Paginas}",
                    pdfBytes.Length,
                    plantillasHtml.Count);

                // Retornar PDF como FileResult
                return File(
                    pdfBytes,
                    "application/pdf",
                    nombreArchivo);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al convertir HTML a PDF");
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        esExitoso = false,
                        mensaje = $"Error al convertir certificado a PDF: {ex.Message}"
                    });
            }
        }

        // 3. Si el formato es HTML (default), retornar JSON con las plantillas HTML
        return Ok(new
        {
            esExitoso = true,
            datos = certificadoGenerado,
            mensaje = "Certificado generado exitosamente"
        });
    }
}

