using Microsoft.AspNetCore.Http;

namespace SaludSa.Ventas.Api.PuntosFinales.Digitalizacion.v1;

/// <summary>
/// Request para crear un documento desde formulario multipart/form-data
/// </summary>
public class CrearDocumentoFormRequest
{
    /// <summary>
    /// Archivo a subir (requerido)
    /// </summary>
    public IFormFile Archivo { get; set; } = null!;

    /// <summary>
    /// Tipo de documento (requerido)
    /// </summary>
    public string IdCatTipoDocumento { get; set; } = string.Empty;

    /// <summary>
    /// Estado del documento (requerido)
    /// </summary>
    public string IdCatEstadoDocumento { get; set; } = string.Empty;

    /// <summary>
    /// Número de certificado (opcional)
    /// </summary>
    public string? NumeroCertificado { get; set; }

    /// <summary>
    /// Referencia externa (opcional)
    /// </summary>
    public string? ReferenciaExterna { get; set; }

    /// <summary>
    /// ID del contrato Affinity (opcional)
    /// </summary>
    public int? IdContratoAffinity { get; set; }

    /// <summary>
    /// Código de digitalización (opcional)
    /// </summary>
    public string? CodigoDigitalizacion { get; set; }
}
