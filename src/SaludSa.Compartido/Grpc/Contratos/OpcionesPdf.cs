namespace SaludSa.Compartido.Grpc.Contratos;

/// <summary>
/// Opciones de configuración para la generación de PDF
/// Se configura en appsettings.json en la sección "Pdf" o "Documentos:Pdf"
/// </summary>
public class OpcionesPdf
{
    public const string SectionName = "Pdf";

    /// <summary>
    /// Ruta al ejecutable de Chrome/Chromium.
    /// Si está vacío o nulo, se detectará automáticamente o se descargará Chromium.
    /// En producción (Docker), configurar con la ruta del Chromium instalado: /usr/bin/chromium-browser
    /// También se puede configurar via variable de entorno PUPPETEER_EXECUTABLE_PATH
    /// </summary>
    public string? ChromiumPath { get; set; }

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
    public int MargenSuperior { get; set; } = 20;

    /// <summary>
    /// Margen inferior en milímetros
    /// </summary>
    public int MargenInferior { get; set; } = 20;

    /// <summary>
    /// Margen izquierdo en milímetros
    /// </summary>
    public int MargenIzquierdo { get; set; } = 20;

    /// <summary>
    /// Margen derecho en milímetros
    /// </summary>
    public int MargenDerecho { get; set; } = 20;

    /// <summary>
    /// Indica si se debe incluir encabezado en cada página
    /// </summary>
    public bool IncluirHeader { get; set; } = true;

    /// <summary>
    /// Indica si se debe incluir pie de página en cada página
    /// </summary>
    public bool IncluirFooter { get; set; } = true;

    /// <summary>
    /// Texto del encabezado (opcional, se puede usar {page} y {toPage} como placeholders)
    /// </summary>
    public string? TextoHeader { get; set; } = "Página {page} de {toPage}";

    /// <summary>
    /// Texto del pie de página (opcional, se puede usar {date} como placeholder)
    /// </summary>
    public string? TextoFooter { get; set; } = "Generado el {date}";

    /// <summary>
    /// Escala del PDF (1.0 = 100%, 0.8 = 80%, 1.2 = 120%)
    /// Ajustar si el texto/imágenes salen más pequeños o grandes de lo esperado
    /// </summary>
    public decimal Escala { get; set; } = 1.0m;

    /// <summary>
    /// Ancho del viewport en píxeles (afecta cómo se renderiza el HTML)
    /// Usar el mismo ancho con el que se diseñó la plantilla original
    /// </summary>
    public int ViewportAncho { get; set; } = 800;

    /// <summary>
    /// Alto del viewport en píxeles
    /// </summary>
    public int ViewportAlto { get; set; } = 1200;

    /// <summary>
    /// Preferir CSS de impresión (@media print) si está disponible
    /// </summary>
    public bool PreferirCssImpresion { get; set; } = true;
}

