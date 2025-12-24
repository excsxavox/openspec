namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;

/// <summary>
/// Opciones de configuración para tiempos de expiración del caché
/// </summary>
public class CacheOptions
{
    public const string SectionName = "Cache";

    /// <summary>
    /// Tiempo de expiración en horas para catálogos básicos (provincias, géneros, etc.)
    /// REQUERIDO: Debe configurarse en appsettings.json en la sección "Cache"
    /// </summary>
    public double? ExpiracionCatalogosHoras { get; set; }

    /// <summary>
    /// Tiempo de expiración en horas para planes (datos que cambian frecuentemente)
    /// REQUERIDO: Debe configurarse en appsettings.json en la sección "Cache"
    /// </summary>
    public double? ExpiracionPlanesHoras { get; set; }

    /// <summary>
    /// Obtiene el TimeSpan para la expiración de catálogos
    /// </summary>
    public TimeSpan ExpiracionCatalogos => TimeSpan.FromHours(ExpiracionCatalogosHoras!.Value);

    /// <summary>
    /// Obtiene el TimeSpan para la expiración de planes
    /// </summary>
    public TimeSpan ExpiracionPlanes => TimeSpan.FromHours(ExpiracionPlanesHoras!.Value);
}

