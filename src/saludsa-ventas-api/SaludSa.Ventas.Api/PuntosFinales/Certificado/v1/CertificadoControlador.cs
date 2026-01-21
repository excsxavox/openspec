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
    private const string EstadoPreventa = "PREVENTA";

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
        var esPreventa = EsPreventa(request.EstadoVentaCodigo);

        // Si tiene NumeroCertificado (sin importar si es PREVENTA o no),
        // verificar si ya existe en BD con Repositorio → descargar del blob
        if (!string.IsNullOrWhiteSpace(request.NumeroCertificado))
        {
            var pdfExistente = await ObtenerCertificadoExistenteAsync(request.NumeroCertificado, cancellationToken);
            if (pdfExistente != null)
            {
                var nombreArchivoExistente = $"{request.NumeroCertificado}{ExtensionPdf}";
                return File(pdfExistente, "application/pdf", nombreArchivoExistente);
            }
        }

        // 1. Generar certificado HTML usando el caso de uso existente
        // Nota: El caso de uso ya maneja la marca de agua:
        //   - SI es PREVENTA: SIN marca de agua
        //   - NO es PREVENTA: CON marca de agua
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

                // Guardar en Blob Storage y actualizar BD si tiene NumeroCertificado
                // (ya verificamos arriba que no existe en BD, así que aquí siempre guardamos)
                if (!string.IsNullOrWhiteSpace(request.NumeroCertificado))
                {
                    // Ignoramos el valor de retorno porque solo necesitamos persistir el PDF
                    _ = await GuardarCertificadoEnBlobAsync(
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

    /// <summary>
    /// Verifica si el estado de la venta es PREVENTA
    /// </summary>
    private static bool EsPreventa(string? estadoVentaCodigo)
    {
        return !string.IsNullOrWhiteSpace(estadoVentaCodigo) &&
               estadoVentaCodigo.Equals(EstadoPreventa, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Obtiene el certificado PDF existente desde el blob si ya fue generado anteriormente
    /// </summary>
    private async Task<byte[]?> ObtenerCertificadoExistenteAsync(
        string numeroCertificado,
        CancellationToken cancellationToken)
    {
        // Buscar el documento en la BD por número de certificado
        var documento = await _documentoRepositorio.ObtenerPorNumeroCertificadoConTrackingAsync(
            numeroCertificado,
            cancellationToken);

        // Si no existe o no tiene Repositorio, retornar null para que se genere
        if (documento == null || string.IsNullOrWhiteSpace(documento.Repositorio))
        {
            return null;
        }

        // Descargar el PDF desde el blob
        var pdfBytes = await _servicioBlobStorage.DescargarCertificadoPdfAsync(
            documento.Repositorio,
            cancellationToken);

        return pdfBytes;
    }
}
