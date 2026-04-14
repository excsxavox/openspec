using System.Text.Json;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Fusiona <see cref="ConsultarIncentivosPorAgenciaRequest.FiltrosDinamicos"/> en la solicitud cuando los campos explícitos vienen vacíos
/// (mismo enfoque que digitalización y reportes). Incluye <c>idLugar</c> (GUIDs como en <c>Ventas.ZonificacionVenta.IdLugar</c>): claves
/// <c>idLugar</c>, <c>id_lugar</c>, <c>idLugares</c>, <c>idsLugar</c>, <c>lugar</c>, <c>lugares</c>; y <c>seleccionadoTodos</c> / <c>seleccionado_todos</c>.
/// Listas con solo blancos o, en <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.IdLugar"/>, sin GUID válido, se tratan como vacías para poder fusionar desde dinámicos.
/// </summary>
public static class FiltrosIncentivosPorAgenciaHelper
{
    /// <summary>
    /// Aplica valores de <see cref="ConsultarIncentivosPorAgenciaRequest.FiltrosDinamicos"/> sobre propiedades vacías.
    /// </summary>
    public static void AplicarFiltrosDinamicos(ConsultarIncentivosPorAgenciaRequest solicitud)
    {
        if (solicitud.FiltrosDinamicos == null || solicitud.FiltrosDinamicos.Count == 0)
        {
            NormalizarIdLugarGuids(solicitud);
            return;
        }

        var ext = solicitud.FiltrosDinamicos;

        FusionarListaSiVacia(solicitud, s => s.Region, (s, v) => s.Region = v, ext, false, "region");
        FusionarListaSiVacia(solicitud, s => s.Zona, (s, v) => s.Zona = v, ext, false, "zona");
        FusionarListaSiVacia(solicitud, s => s.Agencia, (s, v) => s.Agencia = v, ext, false, "agencia");
        FusionarListaSiVacia(
            solicitud,
            s => s.SeleccionadoTodos,
            (s, v) => s.SeleccionadoTodos = v,
            ext,
            false,
            "seleccionadoTodos",
            "seleccionado_todos");
        FusionarListaSiVacia(
            solicitud,
            s => s.IdLugar,
            (s, v) => s.IdLugar = v,
            ext,
            true,
            "idLugar",
            "id_lugar",
            "idLugares",
            "idsLugar",
            "lugar",
            "lugares");

        if (string.IsNullOrWhiteSpace(solicitud.TipoPeriodo)
            && TryGetElemento(ext, "tipoPeriodo", out var tipoPer)
            && !string.IsNullOrWhiteSpace(ElementoACadena(tipoPer)))
        {
            solicitud.TipoPeriodo = ElementoACadena(tipoPer)!.Trim();
        }

        if (string.IsNullOrWhiteSpace(solicitud.Periodo)
            && TryGetElemento(ext, "periodo", out var per)
            && !string.IsNullOrWhiteSpace(ElementoACadena(per)))
        {
            solicitud.Periodo = ElementoACadena(per)!.Trim();
        }

        NormalizarIdLugarGuids(solicitud);
    }

    private static void FusionarListaSiVacia(
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        Func<ConsultarIncentivosPorAgenciaSolicitudDto, List<string>?> obtener,
        Action<ConsultarIncentivosPorAgenciaSolicitudDto, List<string>?> asignar,
        Dictionary<string, JsonElement> ext,
        bool contenidoValidoEsSoloGuid,
        params string[] claves)
    {
        if (!ListaVaciaParaFusion(obtener(solicitud), contenidoValidoEsSoloGuid))
        {
            return;
        }

        foreach (var clave in claves)
        {
            if (!TryGetElemento(ext, clave, out var el))
            {
                continue;
            }

            var lista = ElementoAListaCadenas(el);
            if (lista.Count > 0)
            {
                asignar(solicitud, lista);
                return;
            }
        }
    }

    /// <summary>
    /// Indica si la lista no aporta criterio para bloquear la fusión desde <c>FiltrosDinamicos</c>.
    /// </summary>
    private static bool ListaVaciaParaFusion(List<string>? lista, bool contenidoValidoEsSoloGuid)
    {
        if (lista == null || lista.Count == 0)
        {
            return true;
        }

        if (!contenidoValidoEsSoloGuid)
        {
            return !lista.Any(s => !string.IsNullOrWhiteSpace(s));
        }

        return !lista.Any(s =>
            !string.IsNullOrWhiteSpace(s)
            && Guid.TryParse(s.AsSpan().Trim(), out var g)
            && g != Guid.Empty);
    }

    private static void NormalizarIdLugarGuids(ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        if (solicitud.IdLugar == null || solicitud.IdLugar.Count == 0)
        {
            return;
        }

        var guids = solicitud.IdLugar
            .Select(s => s?.Trim())
            .Where(s => !string.IsNullOrEmpty(s))
            .Select(s => Guid.TryParse(s, out var g) && g != Guid.Empty ? g : (Guid?)null)
            .Where(g => g.HasValue)
            .Select(g => g!.Value.ToString("D", System.Globalization.CultureInfo.InvariantCulture))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        solicitud.IdLugar = guids.Count > 0 ? guids : null;
    }

    private static bool TryGetElemento(Dictionary<string, JsonElement> ext, string nombre, out JsonElement elemento)
    {
        var coincidencia = ext.FirstOrDefault(kv =>
            string.Equals(kv.Key, nombre, StringComparison.OrdinalIgnoreCase));

        if (coincidencia.Key != null)
        {
            elemento = coincidencia.Value;
            return true;
        }

        elemento = default;
        return false;
    }

    private static List<string> ElementoAListaCadenas(JsonElement el)
    {
        return el.ValueKind switch
        {
            JsonValueKind.Array => EnumerarArray(el).ToList(),
            JsonValueKind.String => CadenaALista(el.GetString()),
            JsonValueKind.Number => new List<string>
            {
                el.TryGetInt64(out var n)
                    ? n.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    : el.GetRawText()
            },
            _ => new List<string>()
        };
    }

    private static IEnumerable<string> EnumerarArray(JsonElement arr)
    {
        foreach (var item in arr.EnumerateArray())
        {
            var s = item.ValueKind switch
            {
                JsonValueKind.String => item.GetString(),
                JsonValueKind.Number => item.TryGetInt64(out var n)
                    ? n.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    : item.GetRawText(),
                _ => item.GetRawText()?.Trim('"')
            };

            if (!string.IsNullOrWhiteSpace(s))
            {
                yield return s.Trim();
            }
        }
    }

    private static List<string> CadenaALista(string? s)
    {
        if (string.IsNullOrWhiteSpace(s))
        {
            return new List<string>();
        }

        return new List<string> { s.Trim() };
    }

    private static string? ElementoACadena(JsonElement el)
    {
        return el.ValueKind switch
        {
            JsonValueKind.String => el.GetString(),
            JsonValueKind.Number => el.TryGetInt64(out var n)
                ? n.ToString(System.Globalization.CultureInfo.InvariantCulture)
                : el.GetRawText(),
            _ => null
        };
    }
}
