using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Parte un rango de fechas en tramos de un único mes calendario (resumen, detalle listado y detalle por persona consultan cada tramo al repositorio de listado y luego unen o agrupan en el caso de uso).
/// </summary>
internal static class IncentivosPuntosRangoMensualReporteHelper
{
    private const string MensajeFinAntesInicio = "La fecha fin no puede ser anterior a la fecha inicio.";

    /// <summary>
    /// Obtiene los límites (inclusive) por cada mes calendario entre <paramref name="fechaInicio"/> y <paramref name="fechaFin"/>.
    /// Usa el día calendario en UTC para no desplazar el mes cuando <see cref="DateTime.Kind"/> es <see cref="DateTimeKind.Local"/>
    /// (p. ej. medianoche UTC del 1-ene visto como 31-dic en UTC-5).
    /// </summary>
    public static List<(DateTime Inicio, DateTime Fin)> ObtenerTramosPorMesCalendario(DateTime fechaInicio, DateTime fechaFin)
    {
        var inicioDia = ObtenerDiaCalendarioUtc(fechaInicio);
        var finDia = ObtenerDiaCalendarioUtc(fechaFin);
        if (finDia < inicioDia)
            throw new ValidacionDominioException(MensajeFinAntesInicio);

        var inicioDateOnly = DateOnly.FromDateTime(inicioDia);
        var finDateOnly = DateOnly.FromDateTime(finDia);

        var resultado = new List<(DateTime, DateTime)>();
        var y = inicioDateOnly.Year;
        var m = inicioDateOnly.Month;
        var finY = finDateOnly.Year;
        var finM = finDateOnly.Month;

        while (y < finY || (y == finY && m <= finM))
        {
            var primerDiaMes = new DateTime(y, m, 1, 0, 0, 0, DateTimeKind.Utc);
            var ultimoDiaNumero = DateTime.DaysInMonth(y, m);
            var ultimoDiaMes = new DateTime(y, m, ultimoDiaNumero, 0, 0, 0, DateTimeKind.Utc);
            var primerDiaMesOnly = DateOnly.FromDateTime(primerDiaMes);
            var ultimoDiaMesOnly = DateOnly.FromDateTime(ultimoDiaMes);
            var corteInicioOnly = primerDiaMesOnly > inicioDateOnly ? primerDiaMesOnly : inicioDateOnly;
            var corteFinOnly = ultimoDiaMesOnly < finDateOnly ? ultimoDiaMesOnly : finDateOnly;
            if (corteInicioOnly <= corteFinOnly
                && corteInicioOnly.Year == corteFinOnly.Year
                && corteInicioOnly.Month == corteFinOnly.Month)
            {
                var corteInicio = corteInicioOnly.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                var corteFin = corteFinOnly.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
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

    /// <summary>
    /// Convierte el instante a UTC y devuelve medianoche UTC de ese día civil (año/mes/día en UTC).
    /// <see cref="DateTimeKind.Unspecified"/> usa la convención de .NET (<see cref="DateTime.ToUniversalTime"/> = hora local del servidor).
    /// Con ISO <c>Z</c> el deserializado debe ser <see cref="DateTimeKind.Utc"/> (p. ej. <c>DateTimeStyles.RoundtripKind</c> en JSON).
    /// </summary>
    private static DateTime ObtenerDiaCalendarioUtc(DateTime dt)
    {
        var utc = ConvertirAUtcParaDiaCivil(dt);
        return new DateTime(utc.Year, utc.Month, utc.Day, 0, 0, 0, DateTimeKind.Utc);
    }

    private static DateTime ConvertirAUtcParaDiaCivil(DateTime dt)
    {
        return dt.Kind switch
        {
            DateTimeKind.Utc => dt,
            DateTimeKind.Local => dt.ToUniversalTime(),
            DateTimeKind.Unspecified => dt.ToUniversalTime(),
            _ => dt.ToUniversalTime()
        };
    }
}
