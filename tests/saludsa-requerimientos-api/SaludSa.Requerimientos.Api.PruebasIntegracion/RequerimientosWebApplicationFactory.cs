using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.Requerimientos.Api.PruebasIntegracion;

/// <summary>
/// Factory para pruebas de integración de la API de Requerimientos.
/// Inyecta configuración y servicios de test para permitir ejecutar el pipeline sin Key Vault real.
/// La cadena simulada apunta a LocalDB; las pruebas actuales no resuelven <see cref="Microsoft.EntityFrameworkCore.DbContext"/> (p. ej. GET /), por lo que el pipeline puede ejecutarse en Linux en CI sin instancia SQL.
/// </summary>
public class RequerimientosWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["KeyVault:UrlKeyVault"] = "https://test-requerimientos.vault.azure.net/",
                ["Auditoria:ServicioOrigen"] = "SaludSa.Requerimientos.Api.PruebasIntegracion",
                ["gRPC:ServicioAutenticacionUrl"] = "http://localhost:5001"
            });
        });

        builder.ConfigureTestServices(services =>
        {
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IServicioKeyVault));
            if (descriptor != null)
                services.Remove(descriptor);

            services.AddSingleton<IServicioKeyVault>(new MockServicioKeyVaultRequerimientos());
        });
    }

    /// <summary>
    /// Mock de Key Vault que devuelve una connection string para que el DbContext se construya en tests.
    /// </summary>
    private sealed class MockServicioKeyVaultRequerimientos : IServicioKeyVault
    {
        private const string ConnectionStringTest =
            "Server=(localdb)\\mssqllocaldb;Database=TestRequerimientos;Trusted_Connection=True;MultipleActiveResultSets=true";

        public Task<string> ObtenerSecretoAsync(string nombreSecreto)
        {
            return Task.FromResult(ConnectionStringTest);
        }

        public Task<string?> ObtenerSecretoONuloAsync(string nombreSecreto)
        {
            return Task.FromResult<string?>(ConnectionStringTest);
        }

        public Task<IDictionary<string, string>> ObtenerSecretosAsync(IEnumerable<string> nombresSecretos)
        {
            var dict = new Dictionary<string, string>();
            foreach (var nombre in nombresSecretos)
                dict[nombre] = ConnectionStringTest;
            return Task.FromResult<IDictionary<string, string>>(dict);
        }

        public Task<bool> ExisteSecretoAsync(string nombreSecreto)
        {
            return Task.FromResult(true);
        }

        public Task<IEnumerable<string>> ListarSecretosAsync()
        {
            return Task.FromResult(Enumerable.Empty<string>());
        }

        public Task<bool> EstablecerSecretoAsync(string nombreSecreto, string valor)
        {
            return Task.FromResult(true);
        }

        public Task<bool> EliminarSecretoAsync(string nombreSecreto)
        {
            return Task.FromResult(true);
        }
    }
}

/// <summary>
/// Factory para pruebas que cubren la rama de Program cuando KeyVault:UrlKeyVault no está configurado.
/// No agrega UrlKeyVault para que Program lance InvalidOperationException al construir el host.
/// </summary>
public class RequerimientosWebApplicationFactorySinKeyVault : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Evitar cargar appsettings.Development.json (tiene KeyVault) para que la comprobación de Program lance InvalidOperationException.
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["KeyVault:UrlKeyVault"] = "",
                ["Auditoria:ServicioOrigen"] = "SaludSa.Requerimientos.Api.PruebasIntegracion"
            });
        });
    }
}
