using System.Globalization;

namespace Reportes.Infraestructura.Helpers;

/// <summary>
/// Helper para conversión de fechas que en Fabric/Synapse pueden materializarse como cadena.
/// Centraliza el parseo con varios formatos/culturas para evitar fallos al leer desde el motor.
/// </summary>
public static class FabricDateTimeConversionHelper
{
    /// <summary>
    /// Convierte una cadena a <see cref="DateTime?"/> probando InvariantCulture, es-EC, es-ES y CurrentCulture.
    /// Devuelve la fecha con <see cref="DateTimeKind.Unspecified"/> si el parseo tiene éxito.
    /// </summary>
    /// <param name="value">Cadena a parsear (puede ser null o vacía).</param>
    /// <returns>Fecha parseada o null si no se pudo interpretar.</returns>
    public static DateTime? StringADateTimeNullable(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var s = value.Trim();
        if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind | DateTimeStyles.AllowWhiteSpaces, out var dt))
            return DateTime.SpecifyKind(dt, DateTimeKind.Unspecified);
        if (DateTime.TryParse(s, CultureInfo.GetCultureInfo("es-EC"), DateTimeStyles.AllowWhiteSpaces, out dt))
            return DateTime.SpecifyKind(dt, DateTimeKind.Unspecified);
        if (DateTime.TryParse(s, CultureInfo.GetCultureInfo("es-ES"), DateTimeStyles.AllowWhiteSpaces, out dt))
            return DateTime.SpecifyKind(dt, DateTimeKind.Unspecified);
        if (DateTime.TryParse(s, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, out dt))
            return DateTime.SpecifyKind(dt, DateTimeKind.Unspecified);
        return null;
    }

    /// <summary>
    /// Convierte un <see cref="DateTime?"/> a cadena en formato ISO 8601 round-trip (para el conversor de EF hacia Fabric).
    /// </summary>
    public static string? DateTimeNullableAString(DateTime? value) =>
        value.HasValue ? value.Value.ToString("O", CultureInfo.InvariantCulture) : null;

    /// <summary>
    /// Solo día calendario <c>yyyy-MM-dd</c> (sin hora). Usado en <c>CMP_FECHA_PAGADA</c> del reporte Detalle de Pagos
    /// para que parámetros SQL salgan como <c>nvarchar</c> tipo <c>N'2025-02-01'</c>, alineado a scripts manuales.
    /// </summary>
    public static string? DateTimeNullableACadenaSoloFechaCalendario(DateTime? value) =>
        value.HasValue ? value.Value.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null;
}
