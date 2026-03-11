using System.Collections;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Infraestructura.Incentivos;

/// <summary>
/// Construye las variables GraphQL a partir de parametrosEntrada y contexto.
/// Todas las APIs GraphQL reciben siempre el parámetro "parametros" en formato ParametroIncentivoInput (camelCase);
/// el resto de variables se resuelven desde el contexto.
/// </summary>
public class ConstruirVariablesGraphQL : IConstruirVariablesGraphQL
{
    /// <summary>Nombre de la variable que se envía siempre a todas las APIs GraphQL (lista ParametroIncentivoInput).</summary>
    public const string NombreVariableParametros = "parametros";

    private static readonly IReadOnlyDictionary<string, Func<IReadOnlyDictionary<string, object?>, object?>> Resolvers =
        new Dictionary<string, Func<IReadOnlyDictionary<string, object?>, object?>>(StringComparer.OrdinalIgnoreCase)
        {
            ["idCompania"] = ResolverIdCompania,
            ["fechaInicio"] = ResolverFechaInicio,
            ["fechaFin"] = ResolverFechaFin,
            ["idVendedor"] = ResolverIdVendedor,
            [NombreVariableParametros] = ParametrosAFormatoGraphQL
        };

    /// <inheritdoc />
    public IReadOnlyDictionary<string, object?> ConstruirVariables(
        string parametrosEntrada,
        IReadOnlyDictionary<string, object?> contexto)
    {
        if (contexto == null)
        {
            return new Dictionary<string, object?>();
        }

        var nombres = parametrosEntrada?
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            ?? Array.Empty<string>();

        var resultado = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        foreach (var nombre in nombres)
        {
            if (string.IsNullOrWhiteSpace(nombre))
            {
                continue;
            }

            var clave = nombre.Trim();
            if (Resolvers.TryGetValue(clave, out var resolver))
            {
                resultado[clave] = resolver(contexto);
            }
            else if (ObtenerDelContexto(contexto, clave, out var valor))
            {
                resultado[clave] = valor;
            }
        }

        return resultado;
    }

    /// <summary>
    /// Único punto de conversión de "parametros" para GraphQL: lista con forma ParametroIncentivoInput (camelCase).
    /// Todas las APIs GraphQL reciben esta variable con la misma estructura (Valor, Parametro, TipoParametro, CalculoExtra → valor, parametro, tipoParametro, calculoExtra).
    /// </summary>
    private static object ParametrosAFormatoGraphQL(IReadOnlyDictionary<string, object?> ctx)
    {
        var raw = ObtenerValor(ctx, "Parametros", NombreVariableParametros);
        if (raw == null || raw is not IEnumerable enumerable || raw is string)
        {
            return new List<Dictionary<string, object?>>();
        }

        var lista = new List<Dictionary<string, object?>>();
        foreach (var item in enumerable)
        {
            var d = ItemAParametroIncentivoInputCamelCase(item);
            if (d != null)
            {
                lista.Add(d);
            }
        }

        return lista;
    }

    private static Dictionary<string, object?>? ItemAParametroIncentivoInputCamelCase(object? item)
    {
        if (item == null)
        {
            return null;
        }

        return new Dictionary<string, object?>
        {
            ["valor"] = ObtenerCampo(item, "Valor", "valor"),
            ["parametro"] = ObtenerCampo(item, "Parametro", "parametro"),
            ["tipoParametro"] = ObtenerCampo(item, "TipoParametro", "tipoParametro"),
            ["calculoExtra"] = ObtenerCampo(item, "CalculoExtra", "calculoExtra")
        };
    }

    private static string? ObtenerCampo(object item, params string[] nombres)
    {
        if (item is IReadOnlyDictionary<string, object?> dict)
        {
            var v = ObtenerValorDeDict(dict, nombres);
            return v?.ToString();
        }

        var props = ObjetoADiccionario(item);
        return props != null ? ObtenerValorDeDict(props, nombres)?.ToString() : null;
    }

    private static object? ResolverIdCompania(IReadOnlyDictionary<string, object?> ctx)
    {
        var raw = ObtenerValor(ctx, "CompaniaId", "idCompania");
        if (raw == null)
        {
            return Guid.Empty;
        }

        if (raw is Guid g)
        {
            return g;
        }

        var s = raw.ToString();
        return Guid.TryParse(s, out var parsed) ? parsed : Guid.Empty;
    }

    private static object? ResolverFechaInicio(IReadOnlyDictionary<string, object?> ctx)
    {
        var (inicio, _) = ObtenerRangoMensual(ctx);
        return inicio;
    }

    private static object? ResolverFechaFin(IReadOnlyDictionary<string, object?> ctx)
    {
        var (_, fin) = ObtenerRangoMensual(ctx);
        return fin;
    }

    private static (DateTime inicio, DateTime fin) ObtenerRangoMensual(IReadOnlyDictionary<string, object?> ctx)
    {
        var raw = ObtenerValor(ctx, "Fecha", "fecha");
        var dt = DateTime.UtcNow;
        if (raw != null)
        {
            if (raw is DateTime d)
            {
                dt = d.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(d, DateTimeKind.Utc) : d.ToUniversalTime();
            }
            else if (raw is string s && DateTime.TryParse(s, null, System.Globalization.DateTimeStyles.RoundtripKind, out var parsed))
            {
                dt = parsed.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(parsed, DateTimeKind.Utc) : parsed.ToUniversalTime();
            }
        }

        var inicio = new DateTime(dt.Year, dt.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var fin = inicio.AddMonths(1);
        return (inicio, fin);
    }

    private static object? ResolverIdVendedor(IReadOnlyDictionary<string, object?> ctx)
    {
        var directo = ObtenerValor(ctx, "idVendedor", "IdVendedor");
        if (directo != null)
        {
            if (directo is Guid gu)
            {
                return gu;
            }
            if (Guid.TryParse(directo.ToString(), out var g))
            {
                return g;
            }
        }

        var parametros = ObtenerValor(ctx, "Parametros", "parametros");
        if (parametros is IEnumerable enumerable)
        {
            foreach (var item in enumerable)
            {
                if (item is not IReadOnlyDictionary<string, object?> dict)
                {
                    continue;
                }

                var param = ObtenerValorDeDict(dict, "Parametro", "parametro");
                if (!string.Equals(param?.ToString(), "idVendedor", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var valor = ObtenerValorDeDict(dict, "Valor", "valor");
                if (valor != null && Guid.TryParse(valor.ToString(), out var v))
                {
                    return v;
                }
            }
        }

        return null;
    }

    private static bool ObtenerDelContexto(IReadOnlyDictionary<string, object?> ctx, string clave, out object? valor)
    {
        valor = null;
        if (ctx.TryGetValue(clave, out var v))
        {
            valor = v;
            return true;
        }

        var key = ctx.Keys.FirstOrDefault(k => string.Equals(k, clave, StringComparison.OrdinalIgnoreCase));
        if (key != null && ctx.TryGetValue(key, out var val))
        {
            valor = val;
            return true;
        }

        return false;
    }

    private static object? ObtenerValor(IReadOnlyDictionary<string, object?> ctx, params string[] claves)
    {
        foreach (var c in claves)
        {
            if (ctx.TryGetValue(c, out var v) && v != null)
            {
                return v;
            }
        }

        var key = ctx.Keys.FirstOrDefault(k => claves.Any(clave =>
            string.Equals(k, clave, StringComparison.OrdinalIgnoreCase)));
        return key != null && ctx.TryGetValue(key, out var val) ? val : null;
    }

    private static object? ObtenerValorDeDict(IReadOnlyDictionary<string, object?> dict, params string[] claves)
    {
        foreach (var c in claves)
        {
            if (dict.TryGetValue(c, out var v))
            {
                return v;
            }
        }

        var key = dict.Keys.FirstOrDefault(k => claves.Any(clave =>
            string.Equals(k, clave, StringComparison.OrdinalIgnoreCase)));
        return key != null && dict.TryGetValue(key, out var val) ? val : null;
    }

    private static Dictionary<string, object?>? ObjetoADiccionario(object item)
    {
        if (item == null)
        {
            return null;
        }

        var d = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var prop in item.GetType().GetProperties())
        {
            try
            {
                d[prop.Name] = prop.GetValue(item);
            }
            catch
            {
                // ignorar propiedades no legibles
            }
        }

        return d.Count > 0 ? d : null;
    }
}
