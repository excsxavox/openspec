using System.Net;

namespace SaludSa.Seguridad.Api.PruebasIntegracion;

/// <summary>
/// Pruebas de integración para cubrir el código de arranque (Program) de la API Seguridad.
/// </summary>
public class ProgramCoberturaPruebas
{
    /// <summary>
    /// Ejecuta el endpoint raíz para cubrir la ejecución de Program y el pipeline HTTP.
    /// </summary>
    [Fact]
    public async Task Get_Root_DeberiaDevolverTextoDeApiSeguridad()
    {
        await using var factory = new SeguridadWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("Seguridad", content, StringComparison.OrdinalIgnoreCase);
    }
}
