namespace SaludSa.Compartido.Grpc.Contratos;

/// <summary>
/// Opciones de configuración para la generación de PDF
/// Se configura en appsettings.json en la sección "Pdf" o "Documentos:Pdf"
/// </summary>
public class OpcionesPdf
{
    public const string SectionName = "Pdf";

    /// <summary>
    /// Orientación del documento: "Portrait" o "Landscape"
    /// </summary>
    public string Orientacion { get; set; } = "Portrait";

    /// <summary>
    /// Tamaño del papel: "A4", "Letter", "Legal", etc.
    /// </summary>
    public string TamanoPapel { get; set; } = "A4";

    /// <summary>
    /// Margen superior en milímetros
    /// </summary>
    public int MargenSuperior { get; set; } = 10;

    /// <summary>
    /// Margen inferior en milímetros
    /// </summary>
    public int MargenInferior { get; set; } = 10;

    /// <summary>
    /// Margen izquierdo en milímetros
    /// </summary>
    public int MargenIzquierdo { get; set; } = 10;

    /// <summary>
    /// Margen derecho en milímetros
    /// </summary>
    public int MargenDerecho { get; set; } = 10;

    /// <summary>
    /// Indica si se debe incluir encabezado en cada página
    /// </summary>
    public bool IncluirHeader { get; set; } = true;

    /// <summary>
    /// Indica si se debe incluir pie de página en cada página
    /// </summary>
    public bool IncluirFooter { get; set; } = true;

    /// <summary>
    /// Texto del encabezado (opcional)
    /// Placeholders dinámicos: [page] y [toPage] (wkhtmltopdf los reemplaza automáticamente)
    /// También soporta {page} y {toPage} para compatibilidad
    /// Ejemplo: "Página [page] de [toPage]" o "Certificado - Página {page} de {toPage}"
    /// </summary>
    public string? TextoHeader { get; set; } = "Página [page] de [toPage]";

    /// <summary>
    /// Texto del pie de página (opcional)
    /// Placeholder dinámico: [date] o {date} (se reemplaza con la fecha del certificado proporcionada)
    /// Si no se proporciona fecha del certificado, se usa la fecha actual
    /// Ejemplo: "Generado el [date]" o "Fecha de emisión: {date}"
    /// </summary>
    public string? TextoFooter { get; set; } = "Generado el [date]";
}

