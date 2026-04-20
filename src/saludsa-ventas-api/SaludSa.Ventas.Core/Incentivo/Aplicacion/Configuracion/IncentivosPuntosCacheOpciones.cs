namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Configuracion;

/// <summary>
/// Opciones de caché (p. ej. Redis) para consultas de incentivos por puntos con la misma solicitud.
/// </summary>
public sealed class IncentivosPuntosCacheOpciones
{
    /// <summary>
    /// Nombre de la sección en <c>appsettings</c> (JSON).
    /// </summary>
    public const string NombreSeccion = "IncentivosPuntosCache";

    /// <summary>
    /// Si es <see langword="false"/>, no se lee ni escribe caché aunque Redis esté configurado.
    /// </summary>
    public bool Habilitado { get; set; } = true;

    /// <summary>
    /// Tiempo de vida de las entradas en caché, en minutos. Por defecto 2 minutos; configurable por entorno.
    /// Si el valor configurado es cero o negativo, se usa 2 minutos.
    /// </summary>
    public int TiempoVidaEnMinutos { get; set; } = 2;

    /// <summary>
    /// Obtiene el <see cref="TimeSpan"/> de expiración para guardar en Redis u otro almacén con TTL.
    /// </summary>
    public TimeSpan ObtenerTiempoVidaCache()
    {
        var minutos = TiempoVidaEnMinutos > 0 ? TiempoVidaEnMinutos : 2;
        return TimeSpan.FromMinutes(minutos);
    }
}
