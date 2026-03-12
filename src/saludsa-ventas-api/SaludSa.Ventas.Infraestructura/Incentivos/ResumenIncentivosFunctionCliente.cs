using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Infraestructura.Incentivos;

/// <summary>
/// Cliente HTTP para consumir la API/Function de resumen de incentivos.
/// Usa <see cref="IGraphQLCliente"/> e <see cref="IConstruirVariablesGraphQL"/> cuando el tipo es query/mutation;
/// en caso contrario hace POST JSON con el contexto genérico.
/// </summary>
public partial class ResumenIncentivosFunctionCliente : IResumenIncentivosFunctionCliente
{
    [GeneratedRegex(@"(?:query|mutation)\s+(\w+)", RegexOptions.IgnoreCase)]
    private static partial Regex NombreOperacionRegex();

    [GeneratedRegex(@"\{\s*(\w+)\s*\(")]
    private static partial Regex NombreCampoDeQueryRegex();

    private readonly HttpClient _httpClient;
    private readonly IGraphQLCliente _graphQLCliente;
    private readonly IConstruirVariablesGraphQL _construirVariables;
    private readonly ILoggerPort _loggerPort;

    /// <summary>
    /// Constructor del cliente de la Function de resumen de incentivos.
    /// </summary>
    public ResumenIncentivosFunctionCliente(
        HttpClient httpClient,
        IGraphQLCliente graphQLCliente,
        IConstruirVariablesGraphQL construirVariables,
        IOptions<ResumenIncentivosFunctionOpciones> opciones,
        IConfiguration configuration,
        IServicioKeyVault servicioKeyVault,
        ILoggerPort loggerPort)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _graphQLCliente = graphQLCliente ?? throw new ArgumentNullException(nameof(graphQLCliente));
        _construirVariables = construirVariables ?? throw new ArgumentNullException(nameof(construirVariables));
        _loggerPort = loggerPort ?? throw new ArgumentNullException(nameof(loggerPort));

        var opts = opciones?.Value ?? throw new ArgumentNullException(nameof(opciones));
        var baseUrl = ResolverBaseUrl(opts, configuration, servicioKeyVault);

        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            var url = baseUrl.TrimEnd('/');
            if (!url.EndsWith('/'))
            {
                url += "/";
            }
            _httpClient.BaseAddress = new Uri(url, UriKind.Absolute);
        }

        if (opts.TimeoutSeconds > 0)
        {
            _httpClient.Timeout = TimeSpan.FromSeconds(opts.TimeoutSeconds);
        }
    }

    private static string ResolverBaseUrl(
        ResumenIncentivosFunctionOpciones opts,
        IConfiguration configuration,
        IServicioKeyVault servicioKeyVault)
    {
        if (!string.IsNullOrWhiteSpace(opts.BaseUrl))
        {
            return opts.BaseUrl;
        }

        // Config normal (ej. Functions:ResumenIncentivosFunctionBaseUrl en appsettings.Development.json)
        var urlDesdeConfig = configuration[ResumenIncentivosFunctionOpciones.FunctionsBaseUrlConfigKey]?.Trim();
        if (!string.IsNullOrWhiteSpace(urlDesdeConfig) && Uri.TryCreate(urlDesdeConfig, UriKind.Absolute, out var uriConfig) && uriConfig.Scheme.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            return urlDesdeConfig;
        }

        // Key Vault: nombre del secreto (ej. fn-incentivo-nexsa-dev); el valor del secreto debe ser la URL base completa.
        var nombreSecreto = configuration[ResumenIncentivosFunctionOpciones.KeyVaultBaseUrlSecretConfigKey];
        if (!string.IsNullOrWhiteSpace(nombreSecreto))
        {
            var urlDesdeKeyVault = servicioKeyVault.ObtenerSecretoONuloAsync(nombreSecreto.Trim())
                .GetAwaiter()
                .GetResult();
            var url = urlDesdeKeyVault?.Trim();
            if (!string.IsNullOrWhiteSpace(url))
            {
                if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || !uri.Scheme.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        $"El secreto de Key Vault '{nombreSecreto.Trim()}' debe contener una URL absoluta. Valor actual no es una URI válida.");
                }
                return url;
            }
        }

        throw new InvalidOperationException(
            "No está configurada la URL base de la Function de resumen de incentivos. Configure Incentivos:ResumenFunction:BaseUrl, Functions:ResumenIncentivosFunctionBaseUrl o KeyVault:ResumenIncentivosFunctionBaseUrlSecret.");
    }

    private static readonly JsonSerializerOptions OpcionesJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    /// <inheritdoc />
    public async Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> ObtenerResumenAsync(
        string ruta,
        IReadOnlyDictionary<string, object?> contexto,
        string? parametrosEntrada,
        string? queryGraphQL,
        string? tipoApi,
        CancellationToken cancellationToken = default)
    {
        contexto ??= new Dictionary<string, object?>();

        var usarGraphql = EsGraphql(tipoApi, queryGraphQL);
        if (usarGraphql)
        {
            return await LlamarGraphqlAsync(queryGraphQL!, parametrosEntrada ?? string.Empty, contexto, cancellationToken).ConfigureAwait(false);
        }

        return await LlamarPostJsonAsync(ruta, contexto, cancellationToken).ConfigureAwait(false);
    }

    private static bool EsGraphql(string? tipoApi, string? queryGraphQL)
    {
        var tipoEsGraphql = string.Equals(tipoApi, "query", StringComparison.OrdinalIgnoreCase)
            || string.Equals(tipoApi, "mutation", StringComparison.OrdinalIgnoreCase);
        return tipoEsGraphql && !string.IsNullOrWhiteSpace(queryGraphQL);
    }

    private async Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> LlamarGraphqlAsync(
        string queryGraphQL,
        string parametrosEntrada,
        IReadOnlyDictionary<string, object?> contexto,
        CancellationToken cancellationToken)
    {
        try
        {
            var operationName = ExtraerNombreOperacion(queryGraphQL);
            var variables = _construirVariables.ConstruirVariables(parametrosEntrada, contexto);

            var rutaGraphql = "";
            var jsonRespuesta = await _graphQLCliente
                .EjecutarAsync(rutaGraphql, queryGraphQL, variables, operationName, cancellationToken)
                .ConfigureAwait(false);

            using var doc = JsonDocument.Parse(jsonRespuesta);

            if (!doc.RootElement.TryGetProperty("data", out var dataElement))
            {
                return new List<IReadOnlyDictionary<string, object?>>();
            }

            // La clave en data es el nombre del campo de la query (ej. ventasResumen), no el nombre de la operación; se extrae de la query.
            var claveCampo = ExtraerNombreCampoDeQuery(queryGraphQL);
            if (!dataElement.TryGetProperty(claveCampo, out var resultadoElement))
            {
                return new List<IReadOnlyDictionary<string, object?>>();
            }

            if (resultadoElement.ValueKind != JsonValueKind.Array)
            {
                return new List<IReadOnlyDictionary<string, object?>>();
            }

            var lista = new List<IReadOnlyDictionary<string, object?>>();
            foreach (var elemento in resultadoElement.EnumerateArray())
            {
                var dict = new Dictionary<string, object?>();
                foreach (var prop in elemento.EnumerateObject())
                {
                    dict[prop.Name] = ConvertirJsonElementAObjeto(prop.Value);
                }
                lista.Add(dict);
            }

            return lista;
        }
        catch (HttpRequestException ex)
        {
            _loggerPort.Error("Error de HTTP al llamar al endpoint GraphQL de resumen de incentivos", ex);
            throw new ErrorOperacionException("Error al llamar a la API de resumen de incentivos", ex);
        }
        catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
        {
            _loggerPort.Error("Timeout al llamar al endpoint GraphQL de resumen de incentivos", ex);
            throw new ErrorOperacionException("Timeout al llamar a la API de resumen de incentivos", ex);
        }
        catch (Exception ex) when (ex is not ErrorOperacionException)
        {
            _loggerPort.Error("Error inesperado al llamar al endpoint GraphQL de resumen de incentivos", ex);
            throw new ErrorOperacionException("Error inesperado al obtener resumen de incentivos", ex);
        }
    }

    private async Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> LlamarPostJsonAsync(
        string ruta,
        IReadOnlyDictionary<string, object?> contexto,
        CancellationToken cancellationToken)
    {
        try
        {
            var rutaNormalizada = ruta.TrimStart('/');
            using var contenido = new StringContent(
                JsonSerializer.Serialize(contexto, OpcionesJson),
                Encoding.UTF8,
                "application/json");

            using var respuesta = await _httpClient
                .PostAsync(rutaNormalizada, contenido, cancellationToken)
                .ConfigureAwait(false);

            respuesta.EnsureSuccessStatusCode();

            var bytes = await respuesta.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
            using var doc = JsonDocument.Parse(bytes);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return new List<IReadOnlyDictionary<string, object?>>();
            }

            var lista = new List<IReadOnlyDictionary<string, object?>>();
            foreach (var elemento in doc.RootElement.EnumerateArray())
            {
                var dict = new Dictionary<string, object?>();
                foreach (var prop in elemento.EnumerateObject())
                {
                    dict[prop.Name] = ConvertirJsonElementAObjeto(prop.Value);
                }
                lista.Add(dict);
            }

            return lista;
        }
        catch (HttpRequestException ex)
        {
            _loggerPort.Error("Error de HTTP al llamar a la Function de resumen de incentivos", ex);
            throw new ErrorOperacionException("Error al llamar a la API de resumen de incentivos", ex);
        }
        catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
        {
            _loggerPort.Error("Timeout al llamar a la Function de resumen de incentivos", ex);
            throw new ErrorOperacionException("Timeout al llamar a la API de resumen de incentivos", ex);
        }
        catch (Exception ex) when (ex is not ErrorOperacionException)
        {
            _loggerPort.Error("Error inesperado al llamar a la Function de resumen de incentivos", ex);
            throw new ErrorOperacionException("Error inesperado al obtener resumen de incentivos", ex);
        }
    }

    private static string ExtraerNombreOperacion(string queryGraphQL)
    {
        var match = NombreOperacionRegex().Match(queryGraphQL);
        return match.Success ? match.Groups[1].Value : "GetVentasResumen";
    }

    /// <summary>
    /// Extrae el nombre del campo raíz de la query GraphQL (ej. "ventasResumen" en "query VentasResumen { ventasResumen(...)").
    /// La respuesta viene en data.[nombreCampo]; se usa la query almacenada en BD, sin valores fijos.
    /// </summary>
    private static string ExtraerNombreCampoDeQuery(string queryGraphQL)
    {
        if (string.IsNullOrWhiteSpace(queryGraphQL))
        {
            return string.Empty;
        }

        // Tras el primer '{' de la operación, el siguiente identificador es el nombre del campo (ej. ventasResumen).
        var match = NombreCampoDeQueryRegex().Match(queryGraphQL);
        return match.Success ? match.Groups[1].Value : string.Empty;
    }

    private static object? ConvertirJsonElementAObjeto(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.Null or JsonValueKind.Undefined => null,
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number => element.TryGetDecimal(out var d) ? d : (object)element.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Array => element.EnumerateArray()
                .Select(ConvertirJsonElementAObjeto)
                .ToList(),
            JsonValueKind.Object => element.EnumerateObject()
                .ToDictionary(p => p.Name, p => ConvertirJsonElementAObjeto(p.Value)),
            _ => element.GetRawText()
        };
    }
}
