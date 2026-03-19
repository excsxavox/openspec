using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Utilities.Fecha;
using Reportes.Aplicacion.Validaciones;

namespace Reportes.Aplicacion.Helpers;

/// <summary>
/// Helper compartido para validación y conversión de fechas en reportes.
/// Elimina duplicación de código entre casos de uso.
/// </summary>
public static class FechaHelper
{
    /// <summary>
    /// Valida que FechaHasta no sea null o vacío (es obligatoria)
    /// </summary>
    public static void ValidarFechaHastaObligatoria(string? fechaHasta, string parametroNombre = "request")
    {
        if (string.IsNullOrWhiteSpace(fechaHasta))
        {
            throw new ArgumentException(MensajesValidacion.CampoFechaHastaObligatorioYNoVacio, parametroNombre);
        }
    }

    /// <summary>
    /// Convierte y valida fechas para reportes.
    /// FechaDesde es opcional, FechaHasta es obligatoria.
    /// </summary>
    /// <param name="fechaDesdeStr">Fecha desde (opcional, puede ser null o vacío)</param>
    /// <param name="fechaHastaStr">Fecha hasta (obligatoria)</param>
    /// <returns>Tupla con fechaDesde (nullable) y fechaHasta</returns>
    /// <exception cref="ArgumentException">Si las fechas son inválidas o están fuera de rango</exception>
    public static (DateTime? fechaDesde, DateTime fechaHasta) ConvertirYValidarFechas(
        string? fechaDesdeStr, 
        string fechaHastaStr)
    {
        DateTime? fechaDesde = null;
        
        // Convertir FechaDesde solo si viene (es opcional)
        if (!string.IsNullOrWhiteSpace(fechaDesdeStr))
        {
            fechaDesde = Formato.StringToDateTime(fechaDesdeStr)
                ?? throw new ArgumentException(
                    string.Format(MensajesValidacion.FormatoCampoFechaInvalido, "FechaDesde"));
        }

        // FechaHasta es obligatoria
        var fechaHasta = Formato.StringToDateTime(fechaHastaStr)
            ?? throw new ArgumentException(
                string.Format(MensajesValidacion.FormatoCampoFechaInvalido, "FechaHasta"));

        // Validar que FechaDesde <= FechaHasta (solo si FechaDesde viene)
        if (fechaDesde.HasValue && fechaDesde.Value > fechaHasta)
        {
            throw new ArgumentException(
                $"La fecha 'Desde' ({fechaDesdeStr}) no puede ser mayor que 'Hasta' ({fechaHastaStr})");
        }

        return (fechaDesde, fechaHasta);
    }

    /// <summary>
    /// Convierte una fecha string a DateTime usando Formato.StringToDateTime
    /// </summary>
    /// <param name="fechaStr">String de fecha a convertir</param>
    /// <param name="nombreCampo">Usado en mensajes de validación cuando la conversión falla</param>
    /// <returns>DateTime convertido</returns>
    /// <exception cref="ArgumentException">Si la fecha no puede ser convertida</exception>
    public static DateTime ConvertirFecha(string fechaStr, string nombreCampo)
    {
        try
        {
            var fechaConvertida = Formato.StringToDateTime(fechaStr);

            if (!fechaConvertida.HasValue)
            {
                throw new ArgumentException(
                    string.Format(MensajesValidacion.FormatoCampoFechaInvalido, nombreCampo));
            }

            return fechaConvertida.Value;
        }
        catch (ArgumentException ex)
        {
            throw new ArgumentException($"Error en el campo '{nombreCampo}': {ex.Message}", nombreCampo, ex);
        }
    }

    /// <summary>
    /// Calcula la fecha hasta exclusiva para filtros de rango de fechas.
    /// Si fechaHasta tiene hora 23:59:59 (fin del día), establece el límite exclusivo al inicio del día siguiente (00:00:00).
    /// De lo contrario, agrega 1 día normalmente.
    /// 
    /// Esto asegura que cuando se filtra hasta "13/02/2024", se incluyan todos los registros del día 13
    /// pero se excluyan los del día 14.
    /// </summary>
    /// <param name="fechaHasta">Fecha hasta (inclusive) para el filtro</param>
    /// <returns>Fecha hasta exclusiva que se usará en el filtro &lt; fechaHastaExclusiva</returns>
    public static DateTime CalcularFechaHastaExclusiva(DateTime fechaHasta)
    {
        // Si fechaHasta tiene hora 23:59:59 (fin del día), establecer fechaHastaExclusiva al inicio del día siguiente
        // De lo contrario, agregar 1 día normalmente
        if (fechaHasta.Hour == 23 && fechaHasta.Minute == 59 && fechaHasta.Second == 59)
        {
            // Establecer al inicio del día siguiente (00:00:00)
            return fechaHasta.Date.AddDays(1);
        }
        else
        {
            return fechaHasta.AddDays(1);
        }
    }

    /// <summary>
    /// Límite exclusivo para filtros <c>&gt;= inicio</c> y <c>&lt; limite</c> de modo que <c>FechaHasta</c> incluya
    /// todo el día calendario (23:59:59.999 del día de <paramref name="fechaHasta"/>), aunque el valor convertido traiga hora intermedia.
    /// Usar en reportes de facturación y liquidación con el mismo criterio.
    /// </summary>
    /// <param name="fechaHasta">Instante o fecha cuyo <see cref="DateTime.Date"/> define el último día inclusive.</param>
    /// <returns>Primer instante del día siguiente al día calendario de <paramref name="fechaHasta"/>.</returns>
    public static DateTime ObtenerLimiteExclusivoFinDiaFechaHasta(DateTime fechaHasta)
    {
        return CalcularFechaHastaExclusiva(fechaHasta.Date);
    }
}
