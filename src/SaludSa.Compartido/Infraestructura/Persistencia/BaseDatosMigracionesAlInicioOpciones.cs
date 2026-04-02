namespace SaludSa.Compartido.Infraestructura.Persistencia;

/// <summary>
/// Opciones de configuración para aplicar migraciones de Entity Framework al iniciar la aplicación web.
/// </summary>
public class BaseDatosMigracionesAlInicioOpciones
{
    /// <summary>
    /// Nombre predeterminado de la sección en configuración (p. ej. appsettings: BaseDatos).
    /// </summary>
    public const string NombreSeccionPredeterminado = "BaseDatos";

    /// <summary>
    /// Clave de la propiedad booleana dentro de la sección (p. ej. BaseDatos:AplicarMigracionesAlInicio).
    /// </summary>
    public const string ClaveAplicarMigracionesAlInicio = "AplicarMigracionesAlInicio";

    /// <summary>
    /// Si es <c>true</c>, al iniciar la API se aplican las migraciones EF pendientes del contexto registrado.
    /// </summary>
    public bool AplicarMigracionesAlInicio { get; set; }
}
