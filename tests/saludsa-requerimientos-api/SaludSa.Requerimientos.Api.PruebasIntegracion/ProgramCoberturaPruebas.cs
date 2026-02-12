using System.Net;

namespace SaludSa.Requerimientos.Api.PruebasIntegracion;

/// <summary>
/// Pruebas de integración para cubrir el código de arranque (Program) de la API Requerimientos.
/// </summary>
public class ProgramCoberturaPruebas
{
    [Fact]
    public async Task Get_Root_DeberiaDevolverOkConMensajeDeApi()
    {
        Environment.SetEnvironmentVariable("KeyVault__UrlKeyVault", "https://test-requerimientos.vault.azure.net/");
        Environment.SetEnvironmentVariable("gRPC__ServicioAutenticacionUrl", "http://localhost:5001");
        Environment.SetEnvironmentVariable("gRPC__AutenticacionUrl", "http://localhost:5001");
        Environment.SetEnvironmentVariable("Cors__AllowedOrigins__0", "http://localhost");
        try
        {
            await using var factory = new RequerimientosWebApplicationFactory();
            using var client = factory.CreateClient();

            var response = await client.GetAsync("/");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var content = await response.Content.ReadAsStringAsync();
            Assert.Contains("API Requerimientos", content, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Environment.SetEnvironmentVariable("KeyVault__UrlKeyVault", null);
            Environment.SetEnvironmentVariable("gRPC__ServicioAutenticacionUrl", null);
            Environment.SetEnvironmentVariable("gRPC__AutenticacionUrl", null);
            Environment.SetEnvironmentVariable("Cors__AllowedOrigins__0", null);
        }
    }

    /// <summary>
    /// Cubre la rama de Program donde se lanza InvalidOperationException si KeyVault:UrlKeyVault no está configurado.
    /// </summary>
    [Fact]
    public void CrearAplicacion_SinKeyVaultUrlConfigurado_DeberiaLanzarInvalidOperationException()
    {
        using var factory = new RequerimientosWebApplicationFactorySinKeyVault();

        var ex = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("KeyVault", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UrlKeyVault", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
