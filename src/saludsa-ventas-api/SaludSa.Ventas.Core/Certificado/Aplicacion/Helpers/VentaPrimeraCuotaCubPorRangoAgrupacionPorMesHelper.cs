using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Agrupa por mes calendario de <see cref="VentaConPrimeraCuotaCubPorRangoLectura.FechaVenta"/> y completa meses sin datos en un rango.
/// El repositorio aplica la agrupación tras el join ventas + CUB; aquí se reutiliza para completar el rango solicitado por la API.
/// </summary>
public static class VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper
{
    /// <summary>
    /// Agrupa solo los meses que tienen al menos una fila (omite <c>FechaVenta</c> nula).
    /// </summary>
    /// <param name="filas">Salida plana de la consulta ventas + <c>TEMP_HIS_CUB_PRIMER_CUOTA</c>.</param>
    /// <returns>Meses ordenados cronológicamente con lista y <see cref="VentasPrimeraCuotaCubPorMesLectura.Cantidad"/>.</returns>
    public static List<VentasPrimeraCuotaCubPorMesLectura> AgruparPorMesCalendarioFechaVenta(
        IReadOnlyList<VentaConPrimeraCuotaCubPorRangoLectura> filas)
    {
        if (filas == null || filas.Count == 0)
        {
            return new List<VentasPrimeraCuotaCubPorMesLectura>();
        }

        return filas
            .Where(f => f.FechaVenta.HasValue)
            .GroupBy(f => PrimerDiaMes(f.FechaVenta!.Value))
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var lista = g.ToList();
                var ejecutivos = lista.Select(f => f.IdVendedor).Distinct().Count();
                return new VentasPrimeraCuotaCubPorMesLectura(g.Key, lista, lista.Count, ejecutivos);
            })
            .ToList();
    }

    /// <summary>
    /// Igual que <see cref="AgruparPorMesCalendarioFechaVenta"/> pero incluye todos los meses entre
    /// <paramref name="fechaRangoInicio"/> y <paramref name="fechaRangoFinInclusive"/> (por mes calendario);
    /// los meses sin filas devuelven lista vacía y cantidad 0.
    /// </summary>
    /// <param name="filas">Salida plana de la consulta.</param>
    /// <param name="fechaRangoInicio">Cualquier día del primer mes incluido.</param>
    /// <param name="fechaRangoFinInclusive">Cualquier día del último mes incluido.</param>
    /// <returns>Un elemento por mes en el rango, en orden cronológico.</returns>
    public static List<VentasPrimeraCuotaCubPorMesLectura> AgruparPorMesCalendarioFechaVentaCompletandoRango(
        IReadOnlyList<VentaConPrimeraCuotaCubPorRangoLectura> filas,
        DateTime fechaRangoInicio,
        DateTime fechaRangoFinInclusive)
    {
        return CompletarRangoMesesVacios(
            AgruparPorMesCalendarioFechaVenta(filas ?? Array.Empty<VentaConPrimeraCuotaCubPorRangoLectura>()),
            fechaRangoInicio,
            fechaRangoFinInclusive);
    }

    /// <summary>
    /// Inserta meses faltantes entre <paramref name="fechaRangoInicio"/> y <paramref name="fechaRangoFinInclusive"/>
    /// con listas vacías y cantidad 0, conservando los grupos ya armados (p. ej. salida ya agrupada del repositorio).
    /// </summary>
    /// <param name="mesesConDatos">Meses que tienen al menos una fila o ya vienen como grupos del repositorio; <c>null</c> se trata como vacío.</param>
    /// <param name="fechaRangoInicio">Cualquier día del primer mes incluido en el rango a completar.</param>
    /// <param name="fechaRangoFinInclusive">Cualquier día del último mes incluido.</param>
    /// <returns>Un elemento por mes calendario en el rango, orden cronológico.</returns>
    public static List<VentasPrimeraCuotaCubPorMesLectura> CompletarRangoMesesVacios(
        IReadOnlyList<VentasPrimeraCuotaCubPorMesLectura>? mesesConDatos,
        DateTime fechaRangoInicio,
        DateTime fechaRangoFinInclusive)
    {
        var origen = mesesConDatos ?? Array.Empty<VentasPrimeraCuotaCubPorMesLectura>();
        var porMes = origen.ToDictionary(m => PrimerDiaMes(m.PrimerDiaMesCalendario));

        var inicioMes = PrimerDiaMes(fechaRangoInicio);
        var finMes = PrimerDiaMes(fechaRangoFinInclusive);
        if (inicioMes > finMes)
        {
            return new List<VentasPrimeraCuotaCubPorMesLectura>();
        }

        var resultado = new List<VentasPrimeraCuotaCubPorMesLectura>();
        for (var cursor = inicioMes; cursor <= finMes; cursor = cursor.AddMonths(1))
        {
            if (porMes.TryGetValue(cursor, out var existente))
            {
                resultado.Add(existente);
            }
            else
            {
                resultado.Add(new VentasPrimeraCuotaCubPorMesLectura(cursor, new List<VentaConPrimeraCuotaCubPorRangoLectura>(), 0));
            }
        }

        return resultado;
    }

    /// <summary>
    /// Obtiene las filas del mes cuyo primer día calendario coincide con el de <paramref name="primerDiaMesReferencia"/>.
    /// </summary>
    /// <param name="agrupadasPorMes">Lista devuelta por <see cref="AgruparPorMesCalendarioFechaVentaCompletandoRango"/> u origen equivalente.</param>
    /// <param name="primerDiaMesReferencia">Cualquier fecha dentro del mes buscado.</param>
    /// <returns>Lista de filas de ese mes o vacía si no hay entrada para ese mes.</returns>
    public static List<VentaConPrimeraCuotaCubPorRangoLectura> ObtenerFilasParaPrimerDiaMesCalendario(
        IReadOnlyList<VentasPrimeraCuotaCubPorMesLectura> agrupadasPorMes,
        DateTime primerDiaMesReferencia)
    {
        ArgumentNullException.ThrowIfNull(agrupadasPorMes);
        var meta = PrimerDiaMes(primerDiaMesReferencia);
        foreach (var grupo in agrupadasPorMes)
        {
            if (grupo.PrimerDiaMesCalendario.Year == meta.Year
                && grupo.PrimerDiaMesCalendario.Month == meta.Month)
            {
                return grupo.Filas;
            }
        }

        return new List<VentaConPrimeraCuotaCubPorRangoLectura>();
    }

    private static DateTime PrimerDiaMes(DateTime fecha)
    {
        return new DateTime(fecha.Year, fecha.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
    }
}
