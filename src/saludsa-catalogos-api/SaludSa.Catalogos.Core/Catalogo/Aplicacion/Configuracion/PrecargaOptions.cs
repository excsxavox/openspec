using System.Globalization;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;

/// <summary>
/// Opciones de precarga de catálogos. Sección "Precarga" en appsettings.
/// Solo dos variables: hora diaria (Ecuador) y minutos de reintento si falla.
/// </summary>
public class PrecargaOptions
{
    public const string SectionName = "Precarga";

    /// <summary>
    /// Hora en Ecuador (UTC-5) para ejecutar la precarga una vez al día (formato "HH:mm" o "HH:mm:ss").
    /// Ejemplo: "16:42" = 4:42 PM Ecuador.
    /// </summary>
    public string? HoraPrecargaDiariaUtc { get; set; }

    /// <summary>
    /// Minutos de espera antes de reintentar la precarga si falla.
    /// </summary>
    public int? ReintentoPrecargaMinutos { get; set; }

    /// <summary>
    /// Timeout en segundos para la verificación de Affinity al inicio del ciclo de precarga.
    /// </summary>
    public int? TimeoutAffinitySegundos { get; set; }

    /// <summary>
    /// Obtiene la hora diaria de precarga (Ecuador), o null si no está configurada o el formato es inválido.
    /// </summary>
    public TimeOnly? ObtenerHoraPrecargaDiariaUtc()
    {
        if (string.IsNullOrWhiteSpace(HoraPrecargaDiariaUtc))
            return null;
        return TimeOnly.TryParse(HoraPrecargaDiariaUtc.Trim(), CultureInfo.InvariantCulture, out var hora) ? hora : null;
    }
}
