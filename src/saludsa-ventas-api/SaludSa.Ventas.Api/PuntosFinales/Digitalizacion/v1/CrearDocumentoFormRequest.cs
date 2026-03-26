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
    /// Tipo de documento (opcional, se usa valor por defecto si no se proporciona)
    /// </summary>
    public string? IdCatTipoDocumento { get; set; }

    /// <summary>
    /// Estado del documento (opcional, se usa valor por defecto si no se proporciona)
    /// </summary>
    public string? IdCatEstadoDocumento { get; set; }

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
