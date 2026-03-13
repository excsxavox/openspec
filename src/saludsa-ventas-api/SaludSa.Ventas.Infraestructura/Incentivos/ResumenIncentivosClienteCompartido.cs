using System.Text.Json;
using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.Ventas.Infraestructura.Incentivos;

/// <summary>
/// Utilidades compartidas entre clientes de la Function de resumen de incentivos
/// (resolución de URL base y opciones JSON).
/// </summary>
internal static class ResumenIncentivosClienteCompartido
{
    /// <summary>
    /// Mensaje de excepción cuando no está configurada la URL base de la Function.
    /// </summary>
    internal const string MensajeUrlBaseNoConfigurada =
        "No está configurada la URL base de la Function de resumen de incentivos. Configure Incentivos:ResumenFunction:BaseUrl, Functions:ResumenIncentivosFunctionBaseUrl o KeyVault:ResumenIncentivosFunctionBaseUrlSecret.";

    /// <summary>
    /// Opciones de serialización JSON usadas por los clientes (CamelCase, case insensitive).
    /// </summary>
    internal static readonly JsonSerializerOptions OpcionesJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Resuelve la URL base de la Function desde opciones, configuración o Key Vault.
    /// Prioridad: BaseUrl en opciones, luego config, luego secreto en Key Vault.
    /// </summary>
    /// <param name="opts">Opciones del cliente.</param>
    /// <param name="configuration">Configuración de la aplicación.</param>
    /// <param name="servicioKeyVault">Servicio para leer secretos.</param>
    /// <returns>URL base absoluta.</returns>
    /// <exception cref="InvalidOperationException">Si no hay URL configurada o el valor de Key Vault no es una URI válida.</exception>
    internal static string ResolverBaseUrl(
        ResumenIncentivosFunctionOpciones opts,
        IConfiguration configuration,
        IServicioKeyVault servicioKeyVault)
    {
        if (!string.IsNullOrWhiteSpace(opts.BaseUrl))
        {
            return opts.BaseUrl;
        }

        var urlDesdeConfig = configuration[ResumenIncentivosFunctionOpciones.FunctionsBaseUrlConfigKey]?.Trim();
        if (!string.IsNullOrWhiteSpace(urlDesdeConfig)
            && Uri.TryCreate(urlDesdeConfig, UriKind.Absolute, out var uriConfig)
            && uriConfig.Scheme.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            return urlDesdeConfig;
        }

        var nombreSecreto = configuration[ResumenIncentivosFunctionOpciones.KeyVaultBaseUrlSecretConfigKey];
        if (!string.IsNullOrWhiteSpace(nombreSecreto))
        {
            var nombreSecretoTrim = nombreSecreto.Trim();
            var urlDesdeKeyVault = servicioKeyVault.ObtenerSecretoONuloAsync(nombreSecretoTrim)
                .GetAwaiter()
                .GetResult();
            var url = urlDesdeKeyVault?.Trim();
            if (!string.IsNullOrWhiteSpace(url))
            {
                if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
                    || !uri.Scheme.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        $"El secreto de Key Vault '{nombreSecretoTrim}' debe contener una URL absoluta. Valor actual no es una URI válida.");
                }

                return url;
            }
        }

        throw new InvalidOperationException(MensajeUrlBaseNoConfigurada);
    }
}
