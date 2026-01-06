namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

/// <summary>
/// Configuración del documento Excel con hojas y secciones
/// </summary>
public class ExcelDocument
{
    public List<SheetConfig> Sheets { get; set; } = new();
}

/// <summary>
/// Configuración de una hoja del Excel
/// </summary>
public class SheetConfig
{
    public string Name { get; set; } = string.Empty;
    public List<SectionConfig> Sections { get; set; } = new();
}

/// <summary>
/// Configuración de una sección dentro de una hoja
/// </summary>
public class SectionConfig
{
    public string Type { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public List<string> Headers { get; set; } = new();
    public List<List<string>> Rows { get; set; } = new();
    public List<string> Row { get; set; } = new();
    public int? EmptyRows { get; set; }
}

/// <summary>
/// Respuesta con archivo Excel codificado en base64
/// </summary>
public record PlantillaExcelRespuesta(
    string ArchivoBase64,
    string NombreArchivo,
    string TipoContenido,
    long TamañoBytes
);

