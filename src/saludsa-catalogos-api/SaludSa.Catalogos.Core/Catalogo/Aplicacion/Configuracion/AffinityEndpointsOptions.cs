namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;

/// <summary>
/// Opciones de configuración para los catálogos de Affinity API
/// Configurado en appsettings.json en la sección "Affinity:Catalogos"
/// Usa Dictionary con CatalogoConfig para máxima flexibilidad - agregar/quitar catálogos sin recompilar
/// </summary>
public class AffinityEndpointsOptions
{
    public const string SectionName = "Affinity:Catalogos";

    /// <summary>
    /// Diccionario de configuración de catálogos
    /// Clave: Nombre del catálogo (ej: "provincias", "generos", "ciudades")
    /// Valor: Configuración completa del catálogo (endpoint, tipo, parámetros, etc.)
    /// </summary>
    public Dictionary<string, CatalogoConfig> Catalogos { get; set; } = new();
}

