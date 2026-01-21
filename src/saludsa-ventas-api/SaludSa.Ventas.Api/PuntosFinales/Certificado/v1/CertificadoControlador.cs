using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Infraestructura.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Api.PuntosFinales.Certificado.v1;

[ApiController]
[Route("api/ventas/v1/certificado")]
public class CertificadoControlador : ControllerBase
{
    private const string ExtensionPdf = ".pdf";

    private readonly IGenerarCertificadoCasoDeUso _generarCertificadoCasoDeUso;
    private readonly IServicioPdf _servicioPdf;
    private readonly IConfiguration _configuration;
    private readonly IServicioBlobStorage _servicioBlobStorage;
    private readonly IDocumentoRepositorio _documentoRepositorio;

    public CertificadoControlador(
        IGenerarCertificadoCasoDeUso generarCertificadoCasoDeUso,
        IServicioPdf servicioPdf,
        IConfiguration configuration,
        IServicioBlobStorage servicioBlobStorage,
        IDocumentoRepositorio documentoRepositorio)
    {
        _generarCertificadoCasoDeUso = generarCertificadoCasoDeUso;
        _servicioPdf = servicioPdf;
        _configuration = configuration;
        _servicioBlobStorage = servicioBlobStorage;
        _documentoRepositorio = documentoRepositorio;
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


        // 1. Generar certificado HTML usando el caso de uso existente
        var resultado = await _generarCertificadoCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (!resultado.EsExitoso)
        {
            return BadRequest(new
            {
                esExitoso = false,
                mensaje = resultado.Error
            });
        }

        var certificadoGenerado = resultado.Valor;

        if (certificadoGenerado == null)
        {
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
                return BadRequest(new
                {
                    esExitoso = false,
                    mensaje = "No se encontraron plantillas HTML para convertir a PDF"
                });
            }


            try
            {
                // Enviar TODAS las plantillas - el servicio PDF las procesará como páginas separadas
                // Las páginas [page] y [toPage] se calculan automáticamente por wkhtmltopdf
                var pdfBytes = await _servicioPdf.ConvertirHtmlAPdfAsync(
                    plantillasHtml, // Enviar todas las plantillas
                    opciones: null, // Usar las del appsettings.json
                    cancellationToken: cancellationToken);

                // Si se proporciona NumeroCertificado, guardar en Blob Storage y actualizar documento
                string? urlRepositorio = null;
                if (!string.IsNullOrWhiteSpace(request.NumeroCertificado))
                {
                    urlRepositorio = await GuardarCertificadoEnBlobAsync(
                        pdfBytes, 
                        request.NumeroCertificado, 
                        cancellationToken);
                }

                var nombreArchivo = !string.IsNullOrWhiteSpace(request.NumeroCertificado)
                    ? $"{request.NumeroCertificado}{ExtensionPdf}"
                    : $"certificado_{request.NumeroIdentificacion ?? "sin_identificacion"}_{DateTime.UtcNow:yyyyMMddHHmmss}{ExtensionPdf}";

                // Retornar PDF como FileResult
                return File(
                    pdfBytes,
                    "application/pdf",
                    nombreArchivo);
            }
            catch (Exception ex)
            {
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

    /// <summary>
    /// Guarda el certificado PDF en Blob Storage y actualiza el campo Repositorio en la tabla Documentos
    /// </summary>
    private async Task<string?> GuardarCertificadoEnBlobAsync(
        byte[] pdfBytes,
        string numeroCertificado,
        CancellationToken cancellationToken)
    {
        // Subir el PDF a Blob Storage con el número de certificado como nombre
        var urlRepositorio = await _servicioBlobStorage.SubirCertificadoPdfAsync(
            pdfBytes,
            numeroCertificado,
            cancellationToken);

        // Buscar el documento existente por número de certificado y actualizar el Repositorio
        var documentoExistente = await _documentoRepositorio.ObtenerPorNumeroCertificadoConTrackingAsync(
            numeroCertificado,
            cancellationToken);

        if (documentoExistente != null)
        {
            documentoExistente.Repositorio = urlRepositorio;
            documentoExistente.Tamanio = pdfBytes.Length;
            documentoExistente.FechaGeneracion = DateTime.UtcNow;
            documentoExistente.FechaModificacion = DateTime.UtcNow;
            documentoExistente.UsuarioModificacion = "SISTEMA";

            await _documentoRepositorio.ActualizarAsync(documentoExistente, cancellationToken);
        }

        return urlRepositorio;
    }
}
