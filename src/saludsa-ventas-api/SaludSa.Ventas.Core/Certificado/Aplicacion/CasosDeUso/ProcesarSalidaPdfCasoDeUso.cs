using SaludSa.Compartido.Infraestructura.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para procesar la salida en formato PDF del certificado
/// </summary>
public class ProcesarSalidaPdfCasoDeUso : IProcesarSalidaPdfCasoDeUso
{
    private const string ExtensionPdf = ".pdf";
    private const string IdCatTipoDocumentoCertificado = "c9e8b847-7730-4937-8287-879dbca74db8";
    private const string IdCatEstadoDocumentoGenerado = "e68729ab-9564-4896-b7b8-f5c5ac38acc7";

    private readonly IServicioPdf _servicioPdf;
    private readonly IServicioBlobStorage _servicioBlobStorage;
    private readonly IDocumentoRepositorio _documentoRepositorio;

    public ProcesarSalidaPdfCasoDeUso(
        IServicioPdf servicioPdf,
        IServicioBlobStorage servicioBlobStorage,
        IDocumentoRepositorio documentoRepositorio)
    {
        _servicioPdf = servicioPdf;
        _servicioBlobStorage = servicioBlobStorage;
        _documentoRepositorio = documentoRepositorio;
    }

    public async Task<byte[]> EjecutarAsync(
        GenerarCertificadoRequest request,
        GenerarCertificadoResponse certificadoGenerado,
        CancellationToken cancellationToken = default)
    {
        var plantillasHtml = certificadoGenerado.PlantillasHtml ?? new List<string>();
        
        if (plantillasHtml.Count == 0)
        {
            throw new InvalidOperationException("No se encontraron plantillas HTML para convertir a PDF");
        }

        var pdfBytes = await _servicioPdf.ConvertirHtmlAPdfAsync(
            plantillasHtml,
            opciones: null,
            cancellationToken: cancellationToken);

        // TODO: Temporalmente omitido para evitar error de conexión gRPC a Blob Storage
        // await PersistirCertificadoSiCorrespondeAsync(request, pdfBytes, cancellationToken);

        return pdfBytes;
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
                request.IdContratoAffinity,
                cancellationToken);
        }

        await GuardarCertificadoEnBlobAsync(
            pdfBytes,
            request.NumeroCertificado,
            request.IdVentas,
            cancellationToken);
    }

    /// <summary>
    /// Crea un documento en la tabla Documentos si no existe
    /// </summary>
    private async Task CrearDocumentoSiNoExisteAsync(
        Guid idVentas,
        string numeroCertificado,
        Guid idGeneradoPorUsuario,
        int? idContratoAffinity,
        CancellationToken cancellationToken)
    {
        var documentoExistente = await ObtenerDocumentoPorVentasYNumeroCertificadoAsync(
            idVentas,
            numeroCertificado,
            cancellationToken);

        if (documentoExistente != null)
        {
            return;
        }

        var documento = CrearNuevoDocumento(
            numeroCertificado, 
            idVentas, 
            idGeneradoPorUsuario,
            idContratoAffinity);
        await _documentoRepositorio.CrearAsync(documento, cancellationToken);
    }

    /// <summary>
    /// Guarda el certificado PDF en Blob Storage y actualiza el documento
    /// </summary>
    private async Task GuardarCertificadoEnBlobAsync(
        byte[] pdfBytes,
        string numeroCertificado,
        Guid? idVentas,
        CancellationToken cancellationToken)
    {
        var urlRepositorio = await _servicioBlobStorage.SubirCertificadoPdfAsync(
            pdfBytes,
            numeroCertificado,
            cancellationToken);

        var documentoExistente = await ObtenerDocumentoParaActualizarAsync(
            numeroCertificado,
            idVentas,
            cancellationToken);

        if (documentoExistente == null)
        {
            return;
        }

        ActualizarDocumentoConUrlRepositorio(documentoExistente, urlRepositorio, pdfBytes);
        await _documentoRepositorio.ActualizarAsync(documentoExistente, cancellationToken);
    }

    /// <summary>
    /// Obtiene el documento existente para actualizar según los criterios
    /// </summary>
    private async Task<Documento?> ObtenerDocumentoParaActualizarAsync(
        string numeroCertificado,
        Guid? idVentas,
        CancellationToken cancellationToken)
    {
        if (idVentas.HasValue && idVentas.Value != Guid.Empty)
        {
            return await ObtenerDocumentoPorVentasYNumeroCertificadoAsync(
                idVentas.Value,
                numeroCertificado,
                cancellationToken);
        }

        return await _documentoRepositorio.ObtenerPorNumeroCertificadoConTrackingAsync(
            numeroCertificado,
            cancellationToken);
    }

    /// <summary>
    /// Obtiene un documento existente por IdVentas y NumeroCertificado
    /// </summary>
    private async Task<Documento?> ObtenerDocumentoPorVentasYNumeroCertificadoAsync(
        Guid idVentas,
        string numeroCertificado,
        CancellationToken cancellationToken)
    {
        var documentos = await _documentoRepositorio.ConsultarTodosAsync(
            new ConsultarDocumentosFiltros(
                IdVentas: idVentas,
                IdCatTipoDocumento: IdCatTipoDocumentoCertificado,
                NumeroCertificado: numeroCertificado),
            cancellationToken);

        var documento = documentos
            .FirstOrDefault(d => d.Activo && 
                d.IdCatTipoDocumento == IdCatTipoDocumentoCertificado &&
                d.NumeroCertificado == numeroCertificado);

        if (documento == null)
        {
            return null;
        }

        return await _documentoRepositorio.ObtenerPorIdConTrackingAsync(
            documento.IdDocumentos,
            cancellationToken);
    }

    /// <summary>
    /// Crea un nuevo documento con los valores iniciales
    /// </summary>
    private static Documento CrearNuevoDocumento(
        string numeroCertificado,
        Guid idVentas,
        Guid idGeneradoPorUsuario,
        int? idContratoAffinity = null)
    {
        return new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = idVentas,
            IdCatTipoDocumento = IdCatTipoDocumentoCertificado,
            NumeroCertificado = numeroCertificado,
            Repositorio = string.Empty,
            NombreArchivo = $"{numeroCertificado}{ExtensionPdf}",
            Extension = "pdf",
            Tamanio = 0,
            IdCatEstadoDocumento = IdCatEstadoDocumentoGenerado,
            IdGeneradoPorUsuario = idGeneradoPorUsuario,
            FechaGeneracion = DateTime.UtcNow,
            ReferenciaExterna = null,
            IdContratoAffinity = idContratoAffinity,
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            UsuarioCreacion = "SISTEMA"
        };
    }

    /// <summary>
    /// Actualiza el documento con la URL del repositorio
    /// </summary>
    private static void ActualizarDocumentoConUrlRepositorio(
        Documento documento,
        string urlRepositorio,
        byte[] pdfBytes)
    {
        documento.Repositorio = urlRepositorio;
        documento.Tamanio = pdfBytes.Length;
        documento.FechaGeneracion = DateTime.UtcNow;
        documento.FechaModificacion = DateTime.UtcNow;
        documento.UsuarioModificacion = "SISTEMA";
    }
}
