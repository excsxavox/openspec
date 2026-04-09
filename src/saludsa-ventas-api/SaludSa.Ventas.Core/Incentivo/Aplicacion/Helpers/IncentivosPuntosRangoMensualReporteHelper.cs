using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Parte un rango de fechas en tramos de un único mes calendario para invocar las APIs de incentivos por puntos (que exigen un mes por llamada).
/// </summary>
internal static class IncentivosPuntosRangoMensualReporteHelper
{
    private const string MensajeFinAntesInicio = "La fecha fin no puede ser anterior a la fecha inicio.";

    /// <summary>
    /// Obtiene los límites (inclusive) por cada mes calendario entre <paramref name="fechaInicio"/> y <paramref name="fechaFin"/>.
    /// </summary>
    public static List<(DateTime Inicio, DateTime Fin)> ObtenerTramosPorMesCalendario(DateTime fechaInicio, DateTime fechaFin)
    {
        var inicio = fechaInicio.Date;
        var fin = fechaFin.Date;
        if (fin < inicio)
            throw new ValidacionDominioException(MensajeFinAntesInicio);

        var resultado = new List<(DateTime, DateTime)>();
        var y = inicio.Year;
        var m = inicio.Month;
        var finY = fin.Year;
        var finM = fin.Month;

        while (y < finY || (y == finY && m <= finM))
        {
            var primerDiaMes = new DateTime(y, m, 1, 0, 0, 0, inicio.Kind);
            var ultimoDiaNumero = DateTime.DaysInMonth(y, m);
            var ultimoDiaMes = new DateTime(y, m, ultimoDiaNumero, 0, 0, 0, inicio.Kind);
            var corteInicio = primerDiaMes > inicio ? primerDiaMes : inicio;
            var corteFin = ultimoDiaMes < fin ? ultimoDiaMes : fin;
            if (corteInicio <= corteFin
                && corteInicio.Year == corteFin.Year
                && corteInicio.Month == corteFin.Month)
            {
                resultado.Add((corteInicio, corteFin));
            }

            m++;
            if (m > 12)
            {
                m = 1;
                y++;
            }
        }

        return resultado;
    }
}
