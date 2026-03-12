using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Infraestructura.Incentivos;

/// <summary>
/// Implementación genérica del cliente GraphQL: ejecuta query/mutation y devuelve la respuesta JSON en crudo.
/// </summary>
public class GraphQLCliente : IGraphQLCliente
{
    private readonly HttpClient _httpClient;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Constructor del cliente GraphQL.
    /// </summary>
    public GraphQLCliente(
        HttpClient httpClient,
        IOptions<ResumenIncentivosFunctionOpciones> opciones,
        IConfiguration configuration,
        IServicioKeyVault servicioKeyVault,
        ILoggerPort logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        var opts = opciones?.Value ?? throw new ArgumentNullException(nameof(opciones));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        var baseUrl = ResolverBaseUrl(opts, configuration, servicioKeyVault);
        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            var url = baseUrl.TrimEnd('/');
            // Si la URL ya incluye path (ej. .../api/graphql), no añadir barra final para que POST("") resuelva exactamente esa URL
            if (!ContienePath(url))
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

    /// <inheritdoc />
    public async Task<string> EjecutarAsync(
        string rutaRelativa,
        string query,
        IReadOnlyDictionary<string, object?> variables,
        string? operationName,
        CancellationToken cancellationToken = default)
    {
        var payload = new Dictionary<string, object?>
        {
            ["query"] = query.Trim(),
            ["variables"] = variables,
            ["operationName"] = operationName
        };

        using var contenido = new StringContent(
            JsonSerializer.Serialize(payload, OpcionesJson),
            Encoding.UTF8,
            "application/json");

        // Si la ruta es vacía, se hace POST al BaseAddress tal cual (BaseUrl ya es el endpoint completo)
        var ruta = string.IsNullOrWhiteSpace(rutaRelativa) ? "" : rutaRelativa.TrimStart('/');
        using var respuesta = await _httpClient
            .PostAsync(ruta, contenido, cancellationToken)
            .ConfigureAwait(false);

        respuesta.EnsureSuccessStatusCode();
        return await respuesta.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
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

        var urlDesdeConfig = configuration[ResumenIncentivosFunctionOpciones.FunctionsBaseUrlConfigKey]?.Trim();
        if (!string.IsNullOrWhiteSpace(urlDesdeConfig) && Uri.TryCreate(urlDesdeConfig, UriKind.Absolute, out var uriConfig) && uriConfig.Scheme.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            return urlDesdeConfig;
        }

        var nombreSecreto = configuration[ResumenIncentivosFunctionOpciones.KeyVaultBaseUrlSecretConfigKey];
        if (!string.IsNullOrWhiteSpace(nombreSecreto))
        {
            var urlDesdeKeyVault = servicioKeyVault.ObtenerSecretoONuloAsync(nombreSecreto)
                .GetAwaiter()
                .GetResult();
            if (!string.IsNullOrWhiteSpace(urlDesdeKeyVault))
            {
                return urlDesdeKeyVault;
            }
        }

        throw new InvalidOperationException(
            "No está configurada la URL base de la Function de resumen de incentivos. Configure Incentivos:ResumenFunction:BaseUrl, Functions:ResumenIncentivosFunctionBaseUrl o KeyVault:ResumenIncentivosFunctionBaseUrlSecret.");
    }

    /// <summary>
    /// Indica si la URL base ya incluye un path (más allá de host/puerto).
    /// </summary>
    private bool ContienePath(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        try
        {
            var uri = new Uri(url, UriKind.Absolute);
            var path = uri.AbsolutePath.Trim('/');
            return path.Length > 0;
        }
        catch (Exception ex)
        {
            _logger.Error("[Incentivos] Error al parsear URL base en GraphQLCliente; se asume que no contiene path.", ex);
            return false;
        }
    }

    private static readonly JsonSerializerOptions OpcionesJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };
}
