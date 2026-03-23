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
    /// Valida que FechaDesde no sea null o vacío (es obligatoria).
    /// </summary>
    /// <param name="fechaDesde">Valor del campo FechaDesde.</param>
    /// <param name="parametroNombre">Nombre del parámetro para el mensaje de error.</param>
    public static void ValidarFechaDesdeObligatoria(string? fechaDesde, string parametroNombre = "request")
    {
        if (string.IsNullOrWhiteSpace(fechaDesde))
        {
            throw new ArgumentException(MensajesValidacion.CampoFechaDesdeObligatorioYNoVacio, parametroNombre);
        }
    }

    /// <summary>
    /// Convierte y valida fechas para reportes.
    /// FechaDesde es opcional, FechaHasta es obligatoria.
    /// El filtro es <b>solo por calendario</b> (día, mes, año): se descarta la hora de ambos límites.
    /// </summary>
    /// <param name="fechaDesdeStr">Fecha desde (opcional, puede ser null o vacío)</param>
    /// <param name="fechaHastaStr">Fecha hasta (obligatoria)</param>
    /// <returns>Tupla con fechaDesde (nullable) y fechaHasta, ambas normalizadas a 00:00:00 del día calendario.</returns>
    /// <exception cref="ArgumentException">Si las fechas son inválidas o están fuera de rango</exception>
    public static (DateTime? fechaDesde, DateTime fechaHasta) ConvertirYValidarFechas(
        string? fechaDesdeStr, 
        string fechaHastaStr)
    {
        DateTime? fechaDesde = null;
        
        // FechaDesde: solo día calendario (00:00:00), sin usar hora aunque venga en el string.
        if (!string.IsNullOrWhiteSpace(fechaDesdeStr))
        {
            fechaDesde = Formato.StringToDateTimeInicioDiaRango(fechaDesdeStr).Date;
        }

        // FechaHasta es obligatoria: misma semántica — solo el día calendario (no 23:59:59).
        var fechaHasta = Formato.StringToDateTime(fechaHastaStr)
            ?? throw new ArgumentException(
                string.Format(MensajesValidacion.FormatoCampoFechaInvalido, "FechaHasta"));
        fechaHasta = fechaHasta.Date;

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
    /// Devuelve el día 1 del mes calendario correspondiente a <paramref name="fecha"/> (00:00:00).
    /// Ignora el día del mes de entrada y conserva año y mes.
    /// </summary>
    /// <param name="fecha">Fecha de referencia (solo se usan año y mes).</param>
    /// <returns>Primer instante del mes en el calendario de <paramref name="fecha"/>.</returns>
    public static DateTime NormalizarPrimerDiaDelMes(DateTime fecha)
    {
        var d = fecha.Date;
        return new DateTime(d.Year, d.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
    }

    /// <summary>
    /// Calcula la fecha hasta exclusiva para filtros de rango: inicio del día siguiente al día calendario de <paramref name="fechaHasta"/>.
    /// La hora de <paramref name="fechaHasta"/> no afecta (se usa solo <see cref="DateTime.Date"/>), alineado a filtrar por día/mes/año.
    /// Equivale a <c>WHERE fecha &lt; DATEADD(day, 1, CAST(@hasta AS DATE))</c> en SQL.
    /// </summary>
    /// <param name="fechaHasta">Día calendario inclusive del filtro (típicamente 00:00:00 de ese día).</param>
    /// <returns>Inicio del día siguiente (00:00:00) para usar en <c>&lt; fechaHastaExclusiva</c>.</returns>
    public static DateTime CalcularFechaHastaExclusiva(DateTime fechaHasta)
    {
        return fechaHasta.Date.AddDays(1);
    }

    /// <summary>
    /// Fecha hasta exclusiva para Detalle de Pagos, alineada a <c>CMP_FECHA_PAGADA &lt; @FechaHastaExclusiva</c> en Fabric cuando la UI
    /// muestra rangos tipo «01/03/2025 – 01/04/2025»: el segundo valor es el <b>primer día fuera del período</b> (p. ej.
    /// <c>@FechaHastaExclusiva = '2025-04-01'</c> para cubrir el mes de marzo completo), no el último día inclusive.
    /// Si <paramref name="fechaHasta"/> es día 1 del mes, hay <paramref name="fechaDesde"/> y es estrictamente posterior a «desde»,
    /// se usa <paramref name="fechaHasta"/> tal cual como límite exclusivo (sin sumar un día).
    /// En cualquier otro caso se asume «hasta» = último día <b>inclusive</b> y se aplica <see cref="CalcularFechaHastaExclusiva"/>.
    /// </summary>
    public static DateTime CalcularFechaHastaExclusivaDetallePagos(DateTime? fechaDesde, DateTime fechaHasta)
    {
        var hasta = fechaHasta.Date;
        if (fechaDesde.HasValue
            && hasta.Day == 1
            && hasta > fechaDesde.Value.Date)
            return hasta;

        return CalcularFechaHastaExclusiva(fechaHasta);
    }

    /// <summary>
    /// Límite exclusivo para filtros <c>&gt;= inicio</c> y <c>&lt; limite</c> de modo que <c>FechaHasta</c> incluya
    /// el día calendario (23:59:59.999 del día de <paramref name="fechaHasta"/>), aunque el valor convertido traiga hora intermedia.
    /// Usar en reportes de facturación y liquidación con el mismo criterio.
    /// </summary>
    /// <param name="fechaHasta">Instante o fecha cuyo <see cref="DateTime.Date"/> define el último día inclusive.</param>
    /// <returns>Primer instante del día siguiente al día calendario de <paramref name="fechaHasta"/>.</returns>
    public static DateTime ObtenerLimiteExclusivoFinDiaFechaHasta(DateTime fechaHasta)
    {
        return CalcularFechaHastaExclusiva(fechaHasta.Date);
    }
}
