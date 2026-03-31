namespace SaludSa.IncentivoFunction.Infrastructure.Entidades;

/// <summary>
/// Entidad de sólo lectura para Ventas.Documentos (solo columnas necesarias para digitalización).
/// Se usa para determinar si una venta está digitalizada (CodigoDigitalizacion no null ni vacío).
/// </summary>
internal class DocumentoLectura
{
    /// <summary>
    /// Identificador de la venta asociada al documento.
    /// </summary>
    public Guid IdVentas { get; set; }

    /// <summary>
    /// Código de digitalización; no null ni vacío indica venta digitalizada.
    /// </summary>
    public string? CodigoDigitalizacion { get; set; }

    /// <summary>
    /// Fecha de generación del documento; se usa con <c>CMP_FECHA_PAGADA</c> para validar digitalización a tiempo.
    /// </summary>
    public DateTime? FechaGeneracion { get; set; }
}
