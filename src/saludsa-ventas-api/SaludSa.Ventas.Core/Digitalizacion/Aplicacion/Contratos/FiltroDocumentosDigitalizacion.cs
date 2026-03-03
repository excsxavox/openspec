namespace SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;

/// <summary>
/// Valores del filtro de documentos para la consulta de digitalización (query param Documentos).
/// </summary>
public enum FiltroDocumentosDigitalizacion
{
    /// <summary>Ventas con certificado y sin ningún documento digitalizado.</summary>
    Pendientes,

    /// <summary>Ventas con al menos un documento digitalizado (CodigoDigitalizacion).</summary>
    Digitalizados
}
