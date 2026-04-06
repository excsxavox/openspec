using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Filtra filas del periodo CUB por criterios de zona (jerarquía Usuarios) y calcula distribución por zona.
/// </summary>
public static class VentasPrimeraCuotaCubPorZonaPeriodoHelper
{
    /// <summary>
    /// Deja solo filas cuyo <see cref="VentaConPrimeraCuotaCubPorRangoLectura.IdLugar"/> cumple los criterios de zona.
    /// Si <paramref name="criteriosZona"/> está vacío o solo «todas», no elimina filas.
    /// </summary>
    public static List<VentaConPrimeraCuotaCubPorRangoLectura> FiltrarFilasCubPorCriteriosZona(
        IReadOnlyList<VentaConPrimeraCuotaCubPorRangoLectura> filas,
        IReadOnlyDictionary<Guid, Guid> lugarIdZona,
        IReadOnlyDictionary<Guid, (string? Nombre, string? RutaJerarquia)> zonasConRuta,
        IReadOnlyList<string> criteriosZona)
    {
        ArgumentNullException.ThrowIfNull(filas);
        ArgumentNullException.ThrowIfNull(lugarIdZona);
        ArgumentNullException.ThrowIfNull(zonasConRuta);
        ArgumentNullException.ThrowIfNull(criteriosZona);

        if (!HayCriteriosZonaRestrictivos(criteriosZona))
        {
            return filas.Count == 0 ? new List<VentaConPrimeraCuotaCubPorRangoLectura>() : filas.ToList();
        }

        var salida = new List<VentaConPrimeraCuotaCubPorRangoLectura>(filas.Count);
        foreach (var fila in filas)
        {
            if (FilaCumpleCriteriosZona(fila, lugarIdZona, zonasConRuta, criteriosZona))
            {
                salida.Add(fila);
            }
        }

        return salida;
    }

    /// <summary>
    /// Agrupa por <c>IdZona</c> del lugar de cada fila y cuenta filas; orden estable por nombre de zona.
    /// </summary>
    public static List<VentasPrimeraCuotaCubPorZonaConteoLectura> CalcularDistribucionConteoPorZona(
        IReadOnlyList<VentaConPrimeraCuotaCubPorRangoLectura> filas,
        IReadOnlyDictionary<Guid, Guid> lugarIdZona,
        IReadOnlyDictionary<Guid, (string? Nombre, string? RutaJerarquia)> zonasConRuta)
    {
        ArgumentNullException.ThrowIfNull(filas);
        ArgumentNullException.ThrowIfNull(lugarIdZona);
        ArgumentNullException.ThrowIfNull(zonasConRuta);

        var conteos = new Dictionary<Guid, int>();
        foreach (var fila in filas)
        {
            var idZona = ResolverIdZonaParaLugar(fila.IdLugar, lugarIdZona);
            conteos.TryGetValue(idZona, out var n);
            conteos[idZona] = n + 1;
        }

        var lista = new List<VentasPrimeraCuotaCubPorZonaConteoLectura>(conteos.Count);
        foreach (var kvp in conteos)
        {
            var etiqueta = ResolverEtiquetaZona(kvp.Key, zonasConRuta);
            lista.Add(new VentasPrimeraCuotaCubPorZonaConteoLectura(kvp.Key, etiqueta, kvp.Value));
        }

        return lista
            .OrderBy(x => x.NombreZona ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.IdZona)
            .ToList();
    }

    private static bool HayCriteriosZonaRestrictivos(IReadOnlyList<string> criteriosZona)
    {
        return criteriosZona.Any(c => !IncentivosPorAgenciaJerarquiaGeograficaFiltroHelper.EsValorFiltroTodas(c));
    }

    private static bool FilaCumpleCriteriosZona(
        VentaConPrimeraCuotaCubPorRangoLectura fila,
        IReadOnlyDictionary<Guid, Guid> lugarIdZona,
        IReadOnlyDictionary<Guid, (string? Nombre, string? RutaJerarquia)> zonasConRuta,
        IReadOnlyList<string> criteriosZona)
    {
        var idZona = ResolverIdZonaParaLugar(fila.IdLugar, lugarIdZona);
        if (idZona == Guid.Empty || !zonasConRuta.TryGetValue(idZona, out var datos))
        {
            return false;
        }

        var texto = string.IsNullOrWhiteSpace(datos.RutaJerarquia) ? datos.Nombre : datos.RutaJerarquia;
        return IncentivosPorAgenciaJerarquiaGeograficaFiltroHelper.CoincideRutaJerarquiaConCriteriosRegionYZona(
            texto,
            Array.Empty<string>(),
            criteriosZona);
    }

    private static Guid ResolverIdZonaParaLugar(Guid idLugar, IReadOnlyDictionary<Guid, Guid> lugarIdZona)
    {
        return idLugar != Guid.Empty && lugarIdZona.TryGetValue(idLugar, out var z) ? z : Guid.Empty;
    }

    private static string? ResolverEtiquetaZona(
        Guid idZona,
        IReadOnlyDictionary<Guid, (string? Nombre, string? RutaJerarquia)> zonasConRuta)
    {
        if (idZona == Guid.Empty)
        {
            return null;
        }

        if (!zonasConRuta.TryGetValue(idZona, out var datos))
        {
            return null;
        }

        return string.IsNullOrWhiteSpace(datos.RutaJerarquia) ? datos.Nombre : datos.RutaJerarquia;
    }
}
