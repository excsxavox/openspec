namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;

/// <summary>
/// Configuración para un catálogo específico de Affinity
/// Define cómo obtener y almacenar cada tipo de catálogo
/// </summary>
public class CatalogoConfig
{
    /// <summary>
    /// Ruta relativa del endpoint en Affinity API (ej: "/catalogues/province")
    /// </summary>
    public string Ruta { get; set; } = string.Empty;

    /// <summary>
    /// Nombre de la entidad de dominio (ej: "Provincia", "Ciudad")
    /// Usado para logging y reflexión
    /// </summary>
    public string TipoEntidad { get; set; } = string.Empty;

    /// <summary>
    /// Indica si este catálogo requiere un parámetro ID
    /// Ejemplos: ciudades (requiere provinciaId), planes (requiere sponsorId)
    /// </summary>
    public bool RequiereId { get; set; }

    /// <summary>
    /// Nombre del parámetro query string cuando RequiereId = true
    /// Ejemplos: "id", "sponsor_id", "id_company"
    /// </summary>
    public string? ParametroId { get; set; }

    /// <summary>
    /// Indica si este catálogo debe precargarse automáticamente
    /// Catálogos que requieren ID generalmente no se precargan directamente
    /// </summary>
    public bool Precargable { get; set; } = true;

    /// <summary>
    /// Si es precargable y requiere ID, especifica de dónde obtener los IDs
    /// Ejemplo: Para "ciudades", CatalogoOrigen = "provincias"
    /// </summary>
    public string? CatalogoOrigen { get; set; }

    /// <summary>
    /// Propiedad del catálogo origen que contiene el ID a usar
    /// Ejemplo: Para ciudades desde provincias, usa "Id"
    /// </summary>
    public string? PropiedadIdOrigen { get; set; } = "Id";
}

