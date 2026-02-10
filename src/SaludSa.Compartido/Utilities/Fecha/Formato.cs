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

        fechaStr = fechaStr.Trim();

        DateTime fechaResultado;
        bool tieneHora = false;

        // Intentar parsear con formato de fecha y hora primero
        if (DateTime.TryParseExact(
            fechaStr,
            Constantes.FORMATO_FECHA_HORA,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out fechaResultado))
        {
            tieneHora = true;
        }
        // Si no, intentar con formato solo fecha
        else if (DateTime.TryParseExact(
            fechaStr,
            Constantes.FORMATO_FECHA,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out fechaResultado))
        {
            tieneHora = false;
        }
        else
        {
            // Formato incorrecto
            throw new ArgumentException(
                $"El formato de fecha enviado es incorrecto. " +
                $"El formato esperado es: '{Constantes.FORMATO_FECHA}' o '{Constantes.FORMATO_FECHA_HORA}'. " +
                $"Valor recibido: '{fechaStr}'",
                nameof(fechaStr));
        }

        // Si no viene hora, establecer a 23:59:59 (fin del día)
        if (!tieneHora)
        {
            fechaResultado = fechaResultado.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
        }

        // Validar rango de año (1900-2100)
        if (fechaResultado.Year < 1900 || fechaResultado.Year > 2100)
        {
            throw new ArgumentException(
                $"El año de la fecha está fuera del rango válido (1900-2100). " +
                $"Valor recibido: '{fechaStr}' (año: {fechaResultado.Year})",
                nameof(fechaStr));
        }

        // Validar que la fecha sea válida (DateTime.TryParseExact ya valida esto, pero por seguridad)
        if (fechaResultado == default(DateTime))
        {
            throw new ArgumentException(
                $"La fecha enviada no es válida. " +
                $"Valor recibido: '{fechaStr}'",
                nameof(fechaStr));
        }

        return fechaResultado;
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
    /// Valida si un string está en formato dd/MM/yyyy usando expresión regular generada en tiempo de compilación.
    /// </summary>
    /// <param name="fechaStr">String a validar</param>
    /// <returns>True si el string está en formato dd/MM/yyyy, false en caso contrario</returns>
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
