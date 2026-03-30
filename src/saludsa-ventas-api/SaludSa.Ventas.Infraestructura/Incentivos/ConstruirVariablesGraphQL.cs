using System.Collections;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Infraestructura.Incentivos;

/// <summary>
/// Construye las variables GraphQL a partir de parametrosEntrada y contexto.
/// Resolución dinámica por clave; "parametros" se formatea a lista ParametroIncentivoInput (camelCase) desde el contexto (construida por el caso de uso).
/// </summary>
public class ConstruirVariablesGraphQL : IConstruirVariablesGraphQL
{
    /// <summary>Nombre de la variable que se formatea como lista camelCase para GraphQL.</summary>
    public const string NombreVariableParametros = "parametros";

    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el constructor de variables GraphQL.
    /// </summary>
    public ConstruirVariablesGraphQL(ILoggerPort logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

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
            if (string.Equals(clave, NombreVariableParametros, StringComparison.OrdinalIgnoreCase))
            {
                resultado[clave] = ParametrosAFormatoGraphQL(contexto);
            }
            else if (ObtenerDelContexto(contexto, clave, out var valor))
            {
                resultado[clave] = valor;
            }
        }

        return resultado;
    }

    /// <summary>
    /// Convierte "parametros" del contexto (lista construida por el caso de uso) a formato GraphQL camelCase.
    /// </summary>
    private List<Dictionary<string, object?>> ParametrosAFormatoGraphQL(IReadOnlyDictionary<string, object?> ctx)
    {
        var raw = ObtenerValor(ctx, "Parametros", NombreVariableParametros);
        if (raw is not IEnumerable enumerable || raw is string)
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

    private Dictionary<string, object?>? ItemAParametroIncentivoInputCamelCase(object? item)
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
            ["calculoExtra"] = ObtenerCampo(item, "CalculoExtra", "calculoExtra"),
            ["descripcion"] = ObtenerCampo(item, "Descripcion", "descripcion")
        };
    }

    private string? ObtenerCampo(object item, params string[] nombres)
    {
        if (item is IReadOnlyDictionary<string, object?> dict)
        {
            var v = ObtenerValorDeDict(dict, nombres);
            return v?.ToString();
        }

        var props = ObjetoADiccionario(item);
        return props != null ? ObtenerValorDeDict(props, nombres)?.ToString() : null;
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

    private Dictionary<string, object?>? ObjetoADiccionario(object item)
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
            catch (Exception ex)
            {
                _logger.Error("[Incentivos] Error al leer propiedad al construir variables GraphQL; se omite la propiedad.", ex);
            }
        }

        return d.Count > 0 ? d : null;
    }
}
