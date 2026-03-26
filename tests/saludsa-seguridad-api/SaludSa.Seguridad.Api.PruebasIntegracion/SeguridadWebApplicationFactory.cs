using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.Seguridad.Api.PruebasIntegracion;

/// <summary>
/// Factory para pruebas de integración de la API de Seguridad.
/// Inyecta configuración y servicios de test para permitir ejecutar el pipeline sin dependencias externas reales.
/// </summary>
public class SeguridadWebApplicationFactory : WebApplicationFactory<Program>
{
    /// <summary>
    /// Asegura que Data Protection no intente usar Azure (Key Vault/Blob) durante los tests.
    /// Debe fijarse antes de que se construya el host para que la configuración lo recoja.
    /// </summary>
    static SeguridadWebApplicationFactory()
    {
        Environment.SetEnvironmentVariable("DataProtection__SkipAzure", "true", EnvironmentVariableTarget.Process);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Entorno Testing para que DataProtectionService no exija Key Vault en CI (claves efímeras en memoria).
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["KeyVault:UrlKeyVault"] = string.Empty,
                ["KeyVault:VaultUri"] = string.Empty,
                ["DataProtection:BlobStorageConnectionString"] = string.Empty,
                ["DataProtection:BlobStorageConnectionStringSecretName"] = string.Empty,
                ["DataProtection:BlobStorageAccountName"] = string.Empty,
                ["DataProtection:SkipAzure"] = "true",
                ["ConnectionStrings:SeguridadDb"] = "Server=(localdb)\\mssqllocaldb;Database=TestSeguridad;Trusted_Connection=True;MultipleActiveResultSets=true",
                ["Auditoria:ServicioOrigen"] = "SaludSa.Seguridad.Api.PruebasIntegracion"
            });
        });

        builder.ConfigureTestServices(services =>
        {
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IServicioKeyVault));
            if (descriptor != null)
                services.Remove(descriptor);

            services.AddSingleton<IServicioKeyVault>(new MockServicioKeyVaultSeguridad());
        });
    }

    /// <summary>
    /// Mock de Key Vault para pruebas de la API Seguridad.
    /// </summary>
    private sealed class MockServicioKeyVaultSeguridad : IServicioKeyVault
    {
        public Task<string> ObtenerSecretoAsync(string nombreSecreto)
            => Task.FromResult("valor-test");

        public Task<string?> ObtenerSecretoONuloAsync(string nombreSecreto)
            => Task.FromResult<string?>("valor-test");

        public Task<IDictionary<string, string>> ObtenerSecretosAsync(IEnumerable<string> nombresSecretos)
        {
            var dict = new Dictionary<string, string>();
            foreach (var n in nombresSecretos)
                dict[n] = "valor-test";
            return Task.FromResult<IDictionary<string, string>>(dict);
        }

        public Task<bool> ExisteSecretoAsync(string nombreSecreto)
            => Task.FromResult(true);

        public Task<IEnumerable<string>> ListarSecretosAsync()
            => Task.FromResult(Enumerable.Empty<string>());

        public Task<bool> EstablecerSecretoAsync(string nombreSecreto, string valor)
            => Task.FromResult(true);

        public Task<bool> EliminarSecretoAsync(string nombreSecreto)
            => Task.FromResult(true);
    }
}
