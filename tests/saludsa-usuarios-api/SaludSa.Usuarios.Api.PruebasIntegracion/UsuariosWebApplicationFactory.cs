using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Usuarios.Api;

namespace SaludSa.Usuarios.Api.PruebasIntegracion;

/// <summary>
/// Factory para pruebas de integración de la API de Usuarios.
/// Fija configuración en memoria y sustituye Key Vault para que el host arranque sin Azure ni SQL en la primera petición pública.
/// </summary>
public class UsuariosWebApplicationFactory : WebApplicationFactory<Program>
{
    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["KeyVault:UrlKeyVault"] = string.Empty,
                ["KeyVault:VaultUri"] = string.Empty,
                ["gRPC:PerfilUrl"] = "http://localhost:5002",
                ["gRPC:CatalogosUrl"] = "http://localhost:5006",
                ["gRPC:ServicioAutenticacionUrl"] = "https://localhost:7001",
                ["Auditoria:ServicioOrigen"] = "SaludSa.Usuarios.Api.PruebasIntegracion"
            });
        });

        builder.ConfigureTestServices(services =>
        {
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IServicioKeyVault));
            if (descriptor != null)
            {
                services.Remove(descriptor);
            }

            services.AddSingleton<IServicioKeyVault>(new MockServicioKeyVaultUsuarios());
        });
    }

    /// <summary>
    /// Mock de Key Vault para pruebas de integración.
    /// </summary>
    private sealed class MockServicioKeyVaultUsuarios : IServicioKeyVault
    {
        /// <inheritdoc />
        public Task<string> ObtenerSecretoAsync(string nombreSecreto)
            => Task.FromResult("valor-test");

        /// <inheritdoc />
        public Task<string?> ObtenerSecretoONuloAsync(string nombreSecreto)
            => Task.FromResult<string?>("valor-test");

        /// <inheritdoc />
        public Task<IDictionary<string, string>> ObtenerSecretosAsync(IEnumerable<string> nombresSecretos)
        {
            var dict = new Dictionary<string, string>();
            foreach (var n in nombresSecretos)
            {
                dict[n] = "valor-test";
            }

            return Task.FromResult<IDictionary<string, string>>(dict);
        }

        /// <inheritdoc />
        public Task<bool> ExisteSecretoAsync(string nombreSecreto)
            => Task.FromResult(true);

        /// <inheritdoc />
        public Task<IEnumerable<string>> ListarSecretosAsync()
            => Task.FromResult(Enumerable.Empty<string>());

        /// <inheritdoc />
        public Task<bool> EstablecerSecretoAsync(string nombreSecreto, string valor)
            => Task.FromResult(true);

        /// <inheritdoc />
        public Task<bool> EliminarSecretoAsync(string nombreSecreto)
            => Task.FromResult(true);
    }
}
