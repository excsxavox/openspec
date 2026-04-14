using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Valida un único mes calendario completo.
/// </summary>
public static class ResumenIncentivosVentasMensualRangoMesValidador
{
    /// <summary>
    /// Valida fechas o lanza <see cref="ValidacionDominioException"/>.
    /// </summary>
    public static void ValidarMesCalendarioCompleto(DateTime fechaInicio, DateTime fechaFin)
    {
        var inicio = DateOnly.FromDateTime(fechaInicio.Date);
        var fin = DateOnly.FromDateTime(fechaFin.Date);
        if (fin < inicio)
            throw new ValidacionDominioException("La fecha fin no puede ser anterior a la fecha inicio.");

        if (inicio.Year != fin.Year || inicio.Month != fin.Month)
            throw new ValidacionDominioException("El resumen mensual de incentivos por ventas exige fechas dentro del mismo mes calendario.");

        if (inicio.Day != 1)
            throw new ValidacionDominioException("La fecha de inicio debe ser el primer día del mes.");

        var ultimoDia = DateTime.DaysInMonth(inicio.Year, inicio.Month);
        if (fin.Day != ultimoDia)
            throw new ValidacionDominioException("La fecha fin debe ser el último día del mismo mes que el inicio.");
    }
}
