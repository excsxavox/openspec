namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;

/// <summary>
/// Configuración para un catálogo específico de Affinity
/// Define cómo obtener y almacenar cada tipo de catálogo
/// Soporta 0, 1 o múltiples parámetros
/// </summary>
public class CatalogoConfig
{
    /// <summary>
    /// Ruta relativa del endpoint en Affinity API
    /// Ejemplo: "/catalogues/province"
    /// </summary>
    public string Ruta { get; set; } = string.Empty;

    /// <summary>
    /// Indica si este catálogo debe precargarse automáticamente al iniciar la API
    /// </summary>
    public bool Precargable { get; set; } = true;

    /// <summary>
    /// [LEGACY - Para catálogos con 1 parámetro] 
    /// Catálogo del cual obtener los valores para precargar este catálogo
    /// Ejemplo: Para "ciudades", usar data de "provincias"
    /// </summary>
    public string? UsarDataDe { get; set; }

    /// <summary>
    /// [LEGACY - Para catálogos con 1 parámetro]
    /// Propiedad a extraer del catálogo origen para usar como parámetro
    /// Ejemplo: "id" para extraer el campo id de cada item
    /// </summary>
    public string? ExtraerPropiedad { get; set; } = "id";

    /// <summary>
    /// [LEGACY - Para catálogos con 1 parámetro]
    /// Nombre del query parameter al llamar a Affinity
    /// Ejemplo: "id", "sponsor_id", "id_company"
    /// </summary>
    public string? EnviarComo { get; set; }

    /// <summary>
    /// [NUEVO - Para catálogos con múltiples parámetros]
    /// Lista de parámetros que requiere el catálogo
    /// Si está presente, genera producto cartesiano de todas las combinaciones
    /// </summary>
    public List<ParametroConfig>? Parametros { get; set; }

    /// <summary>
    /// Indica si este catálogo debe usar expiración de planes (más corta) en lugar de expiración de catálogos
    /// Por defecto: false (usa expiración de catálogos)
    /// </summary>
    public bool UsarExpiracionPlanes { get; set; } = false;

    /// <summary>
    /// Indica si este catálogo requiere filtrar solo sponsors activos durante la precarga
    /// Solo aplica si UsarDataDe apunta a "empresas"
    /// Por defecto: false
    /// </summary>
    public bool FiltrarSponsorsActivos { get; set; } = false;

    /// <summary>
    /// Indica si en la respuesta del API se debe filtrar por ítems activos cuando SoloActivos es true.
    /// Considera activo: propiedad "status" = "ACTIVO" (case-insensitive) o propiedad "activo" = true.
    /// Por defecto: false
    /// </summary>
    public bool FiltrarSoloActivosEnRespuesta { get; set; } = false;

    /// <summary>
    /// Indica si este catálogo requiere agregar hierarchy_code recursivamente a los datos
    /// Por defecto: false
    /// </summary>
    public bool AgregarHierarchyCode { get; set; } = false;
}

/// <summary>
/// Configuración de un parámetro individual para catálogos multi-parámetro
/// </summary>
public class ParametroConfig
{
    /// <summary>
    /// Catálogo del cual obtener los valores para este parámetro
    /// </summary>
    public string UsarDataDe { get; set; } = string.Empty;

    /// <summary>
    /// Propiedad a extraer del catálogo origen
    /// </summary>
    public string ExtraerPropiedad { get; set; } = "id";

    /// <summary>
    /// Nombre del query parameter al enviar a Affinity
    /// </summary>
    public string EnviarComo { get; set; } = string.Empty;
}

