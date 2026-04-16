using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Valida periodos de 1, 3 o 12 meses calendario completos y consecutivos (inicio día 1, fin último día del último mes).
/// </summary>
public static class ResumenIncentivosVentasPeriodoMultimesValidador
{
    private const string MensajeFinAntesInicio = "La fecha fin no puede ser anterior a la fecha inicio.";
    private const string MensajeInicioNoEsPrimerDia = "La fecha de inicio debe ser el primer día del mes.";
    private const string MensajeFinNoEsUltimoDia = "La fecha fin debe ser el último día del mes correspondiente al periodo.";
    private const string MensajeCantidadMeses = "El periodo debe abarcar exactamente 1, 3 o 12 meses calendario completos y consecutivos.";
    private const string MensajeFinNoCierraPeriodo = "El rango de fechas no cierra un periodo de meses completos consecutivos.";

    /// <summary>
    /// Valida el rango y devuelve los límites de cada mes (inclusive) en orden cronológico.
    /// </summary>
    /// <param name="fechaInicio">Primer día del primer mes del periodo.</param>
    /// <param name="fechaFin">Último día del último mes del periodo.</param>
    /// <returns>Lista con un elemento por mes (desde <paramref name="fechaInicio"/>).</returns>
    /// <exception cref="ValidacionDominioException">Cuando el periodo no cumple las reglas.</exception>
    public static IReadOnlyList<(DateTime Inicio, DateTime Fin)> ObtenerRangosMensuales(
        DateTime fechaInicio,
        DateTime fechaFin)
    {
        var inicio = fechaInicio.Date;
        var fin = fechaFin.Date;
        if (fin < inicio)
            throw new ValidacionDominioException(MensajeFinAntesInicio);

        if (inicio.Day != 1)
            throw new ValidacionDominioException(MensajeInicioNoEsPrimerDia);

        var ultimoDiaMesFin = DateTime.DaysInMonth(fin.Year, fin.Month);
        if (fin.Day != ultimoDiaMesFin)
            throw new ValidacionDominioException(MensajeFinNoEsUltimoDia);

        var cantidadMeses = (fin.Year - inicio.Year) * 12 + fin.Month - inicio.Month + 1;
        if (cantidadMeses is not (1 or 3 or 12))
            throw new ValidacionDominioException(MensajeCantidadMeses);

        var esperadoUltimo = UltimoDiaDelMes(inicio.AddMonths(cantidadMeses - 1));
        if (fin != esperadoUltimo)
            throw new ValidacionDominioException(MensajeFinNoCierraPeriodo);

        return ConstruirRangosPorMes(inicio.Year, inicio.Month, cantidadMeses);
    }

    private static List<(DateTime Inicio, DateTime Fin)> ConstruirRangosPorMes(int anioInicio, int mesInicio, int cantidadMeses)
    {
        var lista = new List<(DateTime, DateTime)>(cantidadMeses);
        var y = anioInicio;
        var m = mesInicio;
        for (var i = 0; i < cantidadMeses; i++)
        {
            var primerDia = new DateTime(y, m, 1, 0, 0, 0, DateTimeKind.Unspecified);
            var ultimoDia = DateTime.DaysInMonth(y, m);
            var ultimo = new DateTime(y, m, ultimoDia, 0, 0, 0, DateTimeKind.Unspecified);
            lista.Add((primerDia, ultimo));
            m++;
            if (m > 12)
            {
                m = 1;
                y++;
            }
        }

        return lista;
    }

    private static DateTime UltimoDiaDelMes(DateTime cualquierDiaDelMes)
    {
        var ultimo = DateTime.DaysInMonth(cualquierDiaDelMes.Year, cualquierDiaDelMes.Month);
        return new DateTime(cualquierDiaDelMes.Year, cualquierDiaDelMes.Month, ultimo, 0, 0, 0, cualquierDiaDelMes.Kind);
    }
}
