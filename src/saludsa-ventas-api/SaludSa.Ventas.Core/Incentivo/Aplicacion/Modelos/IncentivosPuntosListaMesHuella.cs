using System.Globalization;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Modelos;

/// <summary>
/// Huella estable de una solicitud acotada a un mes calendario (sin paginación ni flags posteriores al tramo mensual),
/// usada para construir la clave Redis de listas cacheables por mes.
/// </summary>
public sealed record IncentivosPuntosListaMesHuella(
    string CompaniaNormalizada,
    string? FechaInicioCalendario,
    string? FechaFinCalendario,
    string? CodigoPerfil,
    List<string>? IdLugar,
    List<string>? Vendedores,
    List<string>? Gerentes,
    string? CodigoIncentivoParametros,
    List<IncentivosPuntosListaMesHuellaPerfil>? Perfiles)
{
    /// <summary>
    /// Construye la huella desde la solicitud del repositorio para un único tramo mensual.
    /// </summary>
    public static IncentivosPuntosListaMesHuella CrearDesdeSolicitudMes(ConsultarIncentivosPuntosSolicitudDto solicitudMes)
    {
        ArgumentNullException.ThrowIfNull(solicitudMes);

        return new IncentivosPuntosListaMesHuella(
            NormalizarCompania(solicitudMes),
            FormatearFechaCalendario(solicitudMes.FechaInicio),
            FormatearFechaCalendario(solicitudMes.FechaFin),
            NormalizarTextoOpcional(solicitudMes.CodigoPerfil),
            OrdenarCadenas(solicitudMes.IdLugar),
            OrdenarCadenas(solicitudMes.Vendedores),
            OrdenarCadenas(solicitudMes.Gerentes),
            NormalizarTextoOpcional(solicitudMes.CodigoIncentivoParametros),
            ConstruirHuellaPerfiles(solicitudMes.Perfiles));
    }

    private static string NormalizarCompania(ConsultarIncentivosPuntosSolicitudDto s)
    {
        var a = (s.CompaniaId ?? string.Empty).Trim();
        if (a.Length > 0)
        {
            return a.ToUpperInvariant();
        }

        return (s.IdCompania ?? string.Empty).Trim().ToUpperInvariant();
    }

    private static string? FormatearFechaCalendario(DateTime? fecha)
    {
        if (!fecha.HasValue)
        {
            return null;
        }

        var d = fecha.Value;
        return d.Year.ToString(CultureInfo.InvariantCulture) + "-"
               + d.Month.ToString("00", CultureInfo.InvariantCulture) + "-"
               + d.Day.ToString("00", CultureInfo.InvariantCulture);
    }

    private static string? NormalizarTextoOpcional(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return null;
        }

        return texto.Trim();
    }

    private static List<string>? OrdenarCadenas(IReadOnlyList<string>? valores)
    {
        if (valores == null || valores.Count == 0)
        {
            return null;
        }

        return valores
            .Select(v => (v ?? string.Empty).Trim())
            .Where(v => v.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(v => v, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static List<IncentivosPuntosListaMesHuellaPerfil>? ConstruirHuellaPerfiles(
        IReadOnlyList<PerfilIncentivoExportacionEntrada>? perfiles)
    {
        if (perfiles == null || perfiles.Count == 0)
        {
            return null;
        }

        return perfiles
            .OrderBy(p => p.IdPerfil)
            .ThenBy(p => p.CodigoPerfil ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .Select(p => new IncentivosPuntosListaMesHuellaPerfil(
                p.IdPerfil,
                NormalizarTextoOpcional(p.CodigoPerfil)))
            .ToList();
    }
}
