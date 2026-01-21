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
    
    // GUIDs de catálogos para Documentos
    private const string IdCatTipoDocumentoCertificado = "c9e8b847-7730-4937-8287-879dbca74db8";
    private const string IdCatEstadoDocumentoGenerado = "e68729ab-9564-4896-b7b8-f5c5ac38acc7";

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
        // Si tiene NumeroCertificado, verificar si ya existe en BD con Repositorio → descargar del blob
        var certificadoExistente = await IntentarObtenerCertificadoExistenteAsync(request, cancellationToken);
        if (certificadoExistente != null)
        {
            return certificadoExistente;
        }

        // 1. Generar certificado HTML usando el caso de uso existente
        var resultado = await _generarCertificadoCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (!resultado.EsExitoso)
        {
            return BadRequest(new { esExitoso = false, mensaje = resultado.Error });
        }

        var certificadoGenerado = resultado.Valor;
        if (certificadoGenerado == null)
        {
            return BadRequest(new { esExitoso = false, mensaje = "Error al generar el certificado" });
        }

        // 2. Determinar formato de salida desde la configuración
        var formatoSalida = _configuration["Certificado:FormatoSalidaPorDefecto"];
        
        if (formatoSalida?.ToLowerInvariant() == "pdf")
        {
            return await ProcesarSalidaPdfAsync(request, certificadoGenerado, cancellationToken);
        }

        // 3. Si el formato es HTML (default), retornar JSON con las plantillas HTML
        return Ok(new { esExitoso = true, datos = certificadoGenerado, mensaje = "Certificado generado exitosamente" });
    }

    /// <summary>
    /// Intenta obtener un certificado existente del blob storage si ya fue generado anteriormente
    /// </summary>
    private async Task<IActionResult?> IntentarObtenerCertificadoExistenteAsync(
        GenerarCertificadoRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.NumeroCertificado))
        {
            return null;
        }

        var pdfExistente = await ObtenerCertificadoExistenteAsync(
            request.IdVentas,
            request.NumeroCertificado,
            cancellationToken);

        if (pdfExistente == null)
        {
            return null;
        }

        var nombreArchivoExistente = $"{request.NumeroCertificado}{ExtensionPdf}";
        return File(pdfExistente, "application/pdf", nombreArchivoExistente);
    }

    /// <summary>
    /// Procesa la generación del certificado en formato PDF
    /// </summary>
    private async Task<IActionResult> ProcesarSalidaPdfAsync(
        GenerarCertificadoRequest request,
        GenerarCertificadoResponse certificadoGenerado,
        CancellationToken cancellationToken)
    {
        var plantillasHtml = certificadoGenerado.PlantillasHtml ?? new List<string>();
        
        if (plantillasHtml.Count == 0)
        {
            return BadRequest(new { esExitoso = false, mensaje = "No se encontraron plantillas HTML para convertir a PDF" });
        }

        try
        {
            var pdfBytes = await _servicioPdf.ConvertirHtmlAPdfAsync(
                plantillasHtml,
                opciones: null,
                cancellationToken: cancellationToken);

            await PersistirCertificadoSiCorrespondeAsync(request, pdfBytes, cancellationToken);

            var nombreArchivo = ObtenerNombreArchivoPdf(request);
            return File(pdfBytes, "application/pdf", nombreArchivo);
        }
        catch (Exception ex)
        {
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new { esExitoso = false, mensaje = $"Error al convertir certificado a PDF: {ex.Message}" });
        }
    }

    /// <summary>
    /// Persiste el certificado en blob storage y base de datos si corresponde
    /// </summary>
    private async Task PersistirCertificadoSiCorrespondeAsync(
        GenerarCertificadoRequest request,
        byte[] pdfBytes,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.NumeroCertificado))
        {
            return;
        }

        var tieneIdVentasValido = request.IdVentas.HasValue && request.IdVentas.Value != Guid.Empty;
        var tieneIdUsuarioValido = request.IdGeneradoPorUsuario.HasValue && request.IdGeneradoPorUsuario.Value != Guid.Empty;

        if (tieneIdVentasValido && tieneIdUsuarioValido)
        {
            await CrearDocumentoSiNoExisteAsync(
                request.IdVentas!.Value,
                request.NumeroCertificado,
                request.IdGeneradoPorUsuario!.Value,
                cancellationToken);
        }

        await GuardarCertificadoEnBlobAsync(
            pdfBytes,
            request.NumeroCertificado,
            request.IdVentas,
            cancellationToken);
    }

    /// <summary>
    /// Genera el nombre del archivo PDF basado en el request
    /// </summary>
    private string ObtenerNombreArchivoPdf(GenerarCertificadoRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.NumeroCertificado))
        {
            return $"{request.NumeroCertificado}{ExtensionPdf}";
        }

        var identificacion = request.NumeroIdentificacion ?? "sin_identificacion";
        return $"certificado_{identificacion}_{DateTime.UtcNow:yyyyMMddHHmmss}{ExtensionPdf}";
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
