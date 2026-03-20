using System.Globalization;
using System.Text.RegularExpressions;
using SaludSa.Compartido.Utilities;

namespace SaludSa.Compartido.Utilities.Fecha;

/// <summary>
/// Utilidades para formateo y conversión de fechas
/// </summary>
public static partial class Formato
{
    /// <summary>
    /// Convierte un DateTime a string con formato dd/MM/yyyy
    /// </summary>
    /// <param name="fecha">Fecha a formatear</param>
    /// <returns>String formateado o null si la fecha es null</returns>
    public static string? DateToString(DateTime? fecha)
    {
        if (!fecha.HasValue)
            return null;

        // Usar solo la fecha sin hora
        var fechaSinHora = fecha.Value.Date;
        return fechaSinHora.ToString(Constantes.FORMATO_FECHA, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Convierte un DateTime a string con formato dd/MM/yyyy HH:mm:ss
    /// </summary>
    /// <param name="fecha">Fecha con hora a formatear</param>
    /// <returns>String formateado o null si la fecha es null</returns>
    public static string? DateTimeToString(DateTime? fecha)
    {
        if (!fecha.HasValue)
            return null;

        return fecha.Value.ToString(Constantes.FORMATO_FECHA_HORA, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Convierte un <see cref="DateTime"/> a cadena solo fecha en formato ISO (yyyy-MM-dd), sin componente de hora.
    /// </summary>
    /// <param name="fecha">Fecha a formatear</param>
    /// <returns>Cadena yyyy-MM-dd</returns>
    public static string DateToIsoDateString(DateTime fecha)
    {
        return fecha.Date.ToString(Constantes.FORMATO_FECHA_ISO, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Convierte un <see cref="DateTime"/> opcional a cadena solo fecha ISO (yyyy-MM-dd), sin componente de hora.
    /// </summary>
    /// <param name="fecha">Fecha a formatear</param>
    /// <returns>Cadena yyyy-MM-dd o null si <paramref name="fecha"/> es null</returns>
    public static string? DateToIsoDateString(DateTime? fecha)
    {
        if (!fecha.HasValue)
            return null;
        return DateToIsoDateString(fecha.Value);
    }

    /// <summary>
    /// Convierte un string a DateTime validando formato, rango y fechas inválidas.
    /// Acepta formatos: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    /// Si no viene hora, se establece a 23:59:59 (fin del día)
    /// </summary>
    /// <param name="fechaStr">String con la fecha a convertir</param>
    /// <returns>DateTime convertido o null si el string es null o vacío</returns>
    /// <exception cref="ArgumentException">Si el formato es incorrecto, la fecha es inválida o está fuera de rango</exception>
    public static DateTime? StringToDateTime(string? fechaStr)
    {
        // Si es null o vacío, retornar null
        if (string.IsNullOrWhiteSpace(fechaStr))
            return null;

        var fechaTrim = fechaStr.Trim();
        var (fechaResultado, tieneHora) = ParseFechaDdMmYyyyOpcionalHora(fechaTrim, nameof(fechaStr));

        // Si no viene hora, establecer a 23:59:59 (fin del día)
        if (!tieneHora)
        {
            fechaResultado = fechaResultado.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
        }

        ValidarAnioYRangoFecha(fechaResultado, fechaTrim, nameof(fechaStr));
        return fechaResultado;
    }

    /// <summary>
    /// Convierte un string a <see cref="DateTime"/> para el límite inferior de un rango de reportes:
    /// si solo viene la fecha (sin hora), usa 00:00:00 de ese día, alineado a SQL del tipo
    /// <c>CMP_FECHA_PAGADA &gt;= 'yyyy-MM-dd'</c> (inicio de día). Si viene hora, se conserva.
    /// </summary>
    /// <param name="fechaStr">Cadena en <see cref="Constantes.FORMATO_FECHA"/> o <see cref="Constantes.FORMATO_FECHA_HORA"/>.</param>
    /// <returns>Fecha/hora del límite inferior.</returns>
    /// <exception cref="ArgumentException">Si el formato es incorrecto o el año está fuera de rango.</exception>
    public static DateTime StringToDateTimeInicioDiaRango(string fechaStr)
    {
        if (string.IsNullOrWhiteSpace(fechaStr))
        {
            throw new ArgumentException(
                "La fecha no puede ser null ni vacía.",
                nameof(fechaStr));
        }

        var fechaTrim = fechaStr.Trim();
        var (fechaResultado, tieneHora) = ParseFechaDdMmYyyyOpcionalHora(fechaTrim, nameof(fechaStr));
        if (!tieneHora)
            fechaResultado = fechaResultado.Date;

        ValidarAnioYRangoFecha(fechaResultado, fechaTrim, nameof(fechaStr));
        return fechaResultado;
    }

    private static (DateTime Fecha, bool TieneHora) ParseFechaDdMmYyyyOpcionalHora(string fechaTrim, string paramName)
    {
        if (DateTime.TryParseExact(
            fechaTrim,
            Constantes.FORMATO_FECHA_HORA,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var conHora))
            return (conHora, true);

        if (DateTime.TryParseExact(
            fechaTrim,
            Constantes.FORMATO_FECHA,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var soloFecha))
            return (soloFecha, false);

        throw new ArgumentException(
            $"El formato de fecha enviado es incorrecto. " +
            $"El formato esperado es: '{Constantes.FORMATO_FECHA}' o '{Constantes.FORMATO_FECHA_HORA}'. " +
            $"Valor recibido: '{fechaTrim}'",
            paramName);
    }

    private static void ValidarAnioYRangoFecha(DateTime fechaResultado, string fechaTrim, string paramName)
    {
        if (fechaResultado.Year < 1900 || fechaResultado.Year > 2100)
        {
            throw new ArgumentException(
                $"El año de la fecha está fuera del rango válido (1900-2100). " +
                $"Valor recibido: '{fechaTrim}' (año: {fechaResultado.Year})",
                paramName);
        }

        if (fechaResultado == default)
        {
            throw new ArgumentException(
                $"La fecha enviada no es válida. " +
                $"Valor recibido: '{fechaTrim}'",
                paramName);
        }
    }

    /// <summary>
    /// Normaliza un string de fecha a formato dd/MM/yyyy.
    /// Si el string está vacío o es null, retorna null.
    /// Si el string ya está en formato dd/MM/yyyy, lo retorna tal cual.
    /// Si el string está en otro formato, intenta parsearlo y convertirlo a dd/MM/yyyy.
    /// Si no se puede parsear, retorna el string original.
    /// </summary>
    /// <param name="fechaStr">String de fecha a normalizar</param>
    /// <returns>Fecha normalizada en formato dd/MM/yyyy o null, o el string original si no se puede parsear</returns>
    public static string? NormalizarFechaString(string? fechaStr)
    {
        if (string.IsNullOrWhiteSpace(fechaStr))
            return null;

        fechaStr = fechaStr.Trim();

        // Si ya está en formato dd/MM/yyyy, retornarlo tal cual
        if (EsFormatoFechaValido(fechaStr))
            return fechaStr;

        // Intentar parsear como DateTime y convertir a dd/MM/yyyy
        // Usar TryParse en lugar de TryParseExact para ser más flexible con formatos
        if (DateTime.TryParse(fechaStr, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
        {
            return fecha.ToString(Constantes.FORMATO_FECHA, CultureInfo.InvariantCulture);
        }

        // Si no se puede parsear, retornar el string original
        return fechaStr;
    }

    /// <summary>
    /// Genera una expresión regular compilada en tiempo de compilación para validar formato dd/MM/yyyy.
    /// </summary>
    /// <returns>Expresión regular para validar formato dd/MM/yyyy</returns>
    [GeneratedRegex(@"^\d{2}/\d{2}/\d{4}$", RegexOptions.None)]
    private static partial Regex FormatoFechaRegex();

    /// <summary>
    /// Verifica si un string está en formato dd/MM/yyyy.
    /// </summary>
    /// <param name="fechaStr">String a verificar</param>
    /// <returns>True si está en formato dd/MM/yyyy, false en caso contrario</returns>
    private static bool EsFormatoFechaValido(string fechaStr)
    {
        return FormatoFechaRegex().IsMatch(fechaStr);
    }
}
