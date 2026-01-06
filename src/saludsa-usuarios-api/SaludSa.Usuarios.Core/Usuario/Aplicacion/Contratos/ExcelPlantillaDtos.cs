namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

/// <summary>
/// Configuración para generar plantilla Excel de usuarios
/// </summary>
public class ExcelTemplateConfig
{
    public GuideConfig Guide { get; set; } = null!;
    public CatalogConfig Catalog { get; set; } = null!;
    public TemplateConfig Template { get; set; } = null!;
}

/// <summary>
/// Configuración de la guía de plantilla
/// </summary>
public class GuideConfig
{
    public string[] Columns { get; set; } = Array.Empty<string>();
    public List<Dictionary<string, string>> Rows { get; set; } = new();
}

/// <summary>
/// Configuración del catálogo de valores
/// </summary>
public class CatalogConfig
{
    public string[] Columns { get; set; } = Array.Empty<string>();
    public List<Dictionary<string, string>> Rows { get; set; } = new();
}

/// <summary>
/// Configuración de la plantilla de carga masiva
/// </summary>
public class TemplateConfig
{
    public List<TemplateColumn> Columns { get; set; } = new();
    public int EmptyRows { get; set; }
}

/// <summary>
/// Configuración de columna de la plantilla
/// </summary>
public class TemplateColumn
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public bool Required { get; set; }
}

