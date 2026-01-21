using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Infraestructura.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Api.PuntosFinales.Certificado.v1;

[ApiController]
[Route("api/ventas/v1/certificado")]
public class CertificadoControlador : ControllerBase
{
    private const string ExtensionPdf = ".pdf";
    private const string EstadoPreventa = "PREVENTA";
    
    // GUIDs de catálogos para Documentos
    private const string IdCatTipoDocumentoCertificado = "c9e8b847-7730-4937-8287-879dbca74db8";
    private const string IdCatEstadoDocumentoGenerado = "e68729ab-9564-4896-b7b8-f5c5ac38acc7";

    private readonly IGenerarCertificadoCasoDeUso _generarCertificadoCasoDeUso;
    private readonly IServicioPdf _servicioPdf;
    private readonly IConfiguration _configuration;
    private readonly IServicioBlobStorage _servicioBlobStorage;
    private readonly IDocumentoRepositorio _documentoRepositorio;
    private readonly IVentaRepositorio _ventaRepositorio;

    public CertificadoControlador(
        IGenerarCertificadoCasoDeUso generarCertificadoCasoDeUso,
        IServicioPdf servicioPdf,
        IConfiguration configuration,
        IServicioBlobStorage servicioBlobStorage,
        IDocumentoRepositorio documentoRepositorio,
        IVentaRepositorio ventaRepositorio)
    {
        _generarCertificadoCasoDeUso = generarCertificadoCasoDeUso;
        _servicioPdf = servicioPdf;
        _configuration = configuration;
        _servicioBlobStorage = servicioBlobStorage;
        _documentoRepositorio = documentoRepositorio;
        _ventaRepositorio = ventaRepositorio;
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

        // Si tiene NumeroCertificado (sin importar si es PREVENTA o no),
        // verificar si ya existe en BD con Repositorio → descargar del blob
        if (!string.IsNullOrWhiteSpace(request.NumeroCertificado))
        {
            var pdfExistente = await ObtenerCertificadoExistenteAsync(
                request.IdVentas,
                request.NumeroCertificado,
                cancellationToken);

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

                // Guardar en Blob Storage y crear/actualizar documento SOLO si se proporciona NumeroCertificado
                if (!string.IsNullOrWhiteSpace(request.NumeroCertificado))
                {
                    // Crear documento si no existe y se proporcionó IdVentas e IdGeneradoPorUsuario
                    if (request.IdVentas.HasValue && request.IdVentas.Value != Guid.Empty &&
                        request.IdGeneradoPorUsuario.HasValue && request.IdGeneradoPorUsuario.Value != Guid.Empty)
                    {
                        await CrearDocumentoSiNoExisteAsync(
                            request.IdVentas.Value,
                            request.NumeroCertificado,
                            request.IdGeneradoPorUsuario.Value,
                            cancellationToken);
                    }

                    // Guardar PDF en Blob Storage y actualizar documento
                    _ = await GuardarCertificadoEnBlobAsync(
                        pdfBytes, 
                        request.NumeroCertificado,
                        request.IdVentas,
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
    /// Crea un documento en la tabla Documentos si no existe cuando se proporciona IdVentas y NumeroCertificado
    /// </summary>
    private async Task CrearDocumentoSiNoExisteAsync(
        Guid idVentas,
        string numeroCertificado,
        Guid idGeneradoPorUsuario,
        CancellationToken cancellationToken)
    {
        // Verificar si ya existe un documento con este IdVentas y NumeroCertificado
        var documentosExistentes = await _documentoRepositorio.ConsultarTodosAsync(
            new ConsultarDocumentosFiltros(
                IdVentas: idVentas,
                IdCatTipoDocumento: IdCatTipoDocumentoCertificado,
                NumeroCertificado: numeroCertificado),
            cancellationToken);

        var documentoExistente = documentosExistentes
            .FirstOrDefault(d => d.Activo && 
                d.IdCatTipoDocumento == IdCatTipoDocumentoCertificado &&
                d.NumeroCertificado == numeroCertificado);

        if (documentoExistente != null)
        {
            // Ya existe, no hacer nada
            return;
        }

        // Crear el documento con valores por defecto
        var documento = new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = idVentas,
            IdCatTipoDocumento = IdCatTipoDocumentoCertificado,
            NumeroCertificado = numeroCertificado,
            Repositorio = string.Empty, // Se actualizará cuando se guarde el PDF en Blob Storage
            NombreArchivo = $"{numeroCertificado}{ExtensionPdf}",
            Extension = "pdf",
            Tamanio = 0, // Se actualizará cuando se guarde el PDF y se calcule su tamaño
            IdCatEstadoDocumento = IdCatEstadoDocumentoGenerado,
            IdGeneradoPorUsuario = idGeneradoPorUsuario,
            FechaGeneracion = DateTime.UtcNow,
            ReferenciaExterna = null, // Campo opcional, se puede actualizar después si es necesario
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            UsuarioCreacion = "SISTEMA"
        };

        await _documentoRepositorio.CrearAsync(documento, cancellationToken);
    }

    /// <summary>
    /// Guarda el certificado PDF en Blob Storage y actualiza el campo Repositorio en la tabla Documentos
    /// </summary>
    private async Task<string?> GuardarCertificadoEnBlobAsync(
        byte[] pdfBytes,
        string numeroCertificado,
        Guid? idVentas,
        CancellationToken cancellationToken)
    {
        // Subir el PDF a Blob Storage con el número de certificado como nombre
        var urlRepositorio = await _servicioBlobStorage.SubirCertificadoPdfAsync(
            pdfBytes,
            numeroCertificado,
            cancellationToken);

        // Buscar el documento existente para actualizar el Repositorio
        Documento? documentoExistente = null;

        if (idVentas.HasValue && idVentas.Value != Guid.Empty)
        {
            // Buscar por IdVentas y NumeroCertificado si se proporciona IdVentas
            var documentos = await _documentoRepositorio.ConsultarTodosAsync(
                new ConsultarDocumentosFiltros(
                    IdVentas: idVentas.Value,
                    IdCatTipoDocumento: IdCatTipoDocumentoCertificado,
                    NumeroCertificado: numeroCertificado),
                cancellationToken);

            documentoExistente = documentos
                .FirstOrDefault(d => d.Activo && 
                    d.IdCatTipoDocumento == IdCatTipoDocumentoCertificado &&
                    d.NumeroCertificado == numeroCertificado);

            // Si encontramos el documento, necesitamos obtenerlo con tracking para actualizarlo
            if (documentoExistente != null)
            {
                documentoExistente = await _documentoRepositorio.ObtenerPorIdConTrackingAsync(
                    documentoExistente.IdDocumentos,
                    cancellationToken);
            }
        }
        else
        {
            // Buscar solo por número de certificado (comportamiento anterior)
            documentoExistente = await _documentoRepositorio.ObtenerPorNumeroCertificadoConTrackingAsync(
                numeroCertificado,
                cancellationToken);
        }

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
        return await ObtenerCertificadoExistenteAsync(null, numeroCertificado, cancellationToken);
    }

    /// <summary>
    /// Obtiene el certificado PDF existente desde el blob si ya fue generado anteriormente
    /// Busca por IdVentas y NumeroCertificado si se proporciona IdVentas, o solo por NumeroCertificado si no
    /// </summary>
    private async Task<byte[]?> ObtenerCertificadoExistenteAsync(
        Guid? idVentas,
        string numeroCertificado,
        CancellationToken cancellationToken)
    {
        Documento? documento = null;

        if (idVentas.HasValue && idVentas.Value != Guid.Empty)
        {
            // Buscar por IdVentas y NumeroCertificado
            var documentos = await _documentoRepositorio.ConsultarTodosAsync(
                new ConsultarDocumentosFiltros(
                    IdVentas: idVentas.Value,
                    NumeroCertificado: numeroCertificado),
                cancellationToken);

            documento = documentos
                .FirstOrDefault(d => d.Activo && d.NumeroCertificado == numeroCertificado);
        }
        else
        {
            // Buscar solo por número de certificado
            documento = await _documentoRepositorio.ObtenerPorNumeroCertificadoConTrackingAsync(
                numeroCertificado,
                cancellationToken);
        }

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
