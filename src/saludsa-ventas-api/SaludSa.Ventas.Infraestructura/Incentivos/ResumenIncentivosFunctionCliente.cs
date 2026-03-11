using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Infraestructura.Incentivos;

/// <summary>
/// Cliente HTTP para consumir la API/Function de resumen de incentivos.
/// La URL base se obtiene de Key Vault (parametrizada) o de opciones; si no está configurada, se usa localhost como fallback.
/// </summary>
public class ResumenIncentivosFunctionCliente : IResumenIncentivosFunctionCliente
{
    private readonly HttpClient _httpClient;
    private readonly ILoggerPort _loggerPort;

    /// <summary>
    /// Constructor del cliente de la Function de resumen de incentivos.
    /// La base del dominio se resuelve desde Key Vault (nombre del secreto en config) o fallback a localhost.
    /// </summary>
    public ResumenIncentivosFunctionCliente(
        HttpClient httpClient,
        IOptions<ResumenIncentivosFunctionOpciones> opciones,
        IConfiguration configuration,
        IServicioKeyVault servicioKeyVault,
        ILoggerPort loggerPort)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _loggerPort = loggerPort ?? throw new ArgumentNullException(nameof(loggerPort));

        var opts = opciones?.Value ?? throw new ArgumentNullException(nameof(opciones));
        var baseUrl = ResolverBaseUrl(opts, configuration, servicioKeyVault);

        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            var url = baseUrl.TrimEnd('/');
            if (!url.EndsWith("/", StringComparison.Ordinal))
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

    /// <summary>
    /// Resuelve la URL base: opciones.BaseUrl, luego Key Vault (secret configurado), luego fallback localhost.
    /// </summary>
    private static string ResolverBaseUrl(
        ResumenIncentivosFunctionOpciones opts,
        IConfiguration configuration,
        IServicioKeyVault servicioKeyVault)
    {
        if (!string.IsNullOrWhiteSpace(opts.BaseUrl))
        {
            return opts.BaseUrl;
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

        return ResumenIncentivosFunctionOpciones.BaseUrlFallbackLocalhost;
    }

    private static readonly JsonSerializerOptions OpcionesJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    /// <inheritdoc />
    public async Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> ObtenerResumenAsync(
        string ruta,
        ResumenIncentivosApiRequestBody body,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ruta))
        {
            throw new ArgumentException("La ruta no puede ser nula o vacía", nameof(ruta));
        }
        if (body == null)
        {
            throw new ArgumentNullException(nameof(body));
        }

        try
        {
            var rutaNormalizada = ruta.TrimStart('/');
            using var respuesta = await _httpClient
                .PostAsJsonAsync(rutaNormalizada, body, OpcionesJson, cancellationToken)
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
