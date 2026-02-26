using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using SaludSa.ConexionExterna.Core.Aplicacion.Config;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.ConexionExterna.Api.Config;

/// <summary>
/// Configurador de opciones Servialamode desde Key Vault (solo ConexionExterna).
/// Lee el nombre del secreto en KeyVault:ServialamodeBaseUrlSecret y obtiene la URL desde Key Vault; sin fallbacks.
/// </summary>
internal class ConfigureServialamodeClienteOptions : IConfigureOptions<ServialamodeClienteOptions>
{
    private readonly IServicioKeyVault _keyVault;
    private readonly IConfiguration _configuration;

    public ConfigureServialamodeClienteOptions(IServicioKeyVault keyVault, IConfiguration configuration)
    {
        _keyVault = keyVault ?? throw new ArgumentNullException(nameof(keyVault));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    /// <inheritdoc />
    public void Configure(ServialamodeClienteOptions options)
    {
        var secretName = _configuration["KeyVault:ServialamodeBaseUrlSecret"]
            ?? throw new InvalidOperationException(
                "KeyVault:ServialamodeBaseUrlSecret no está configurado (ej. servialamo-endpoint-dependents).");

        var baseUrl = _keyVault.ObtenerSecretoAsync(secretName).GetAwaiter().GetResult();
        options.BaseUrl = baseUrl ?? string.Empty;
    }
}
