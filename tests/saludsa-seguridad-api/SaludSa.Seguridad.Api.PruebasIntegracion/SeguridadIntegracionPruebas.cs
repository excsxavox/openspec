using System.Net;

namespace SaludSa.Seguridad.Api.PruebasIntegracion;

/// <summary>
/// Pruebas de integración básicas para la API de Seguridad.
/// </summary>
public class SeguridadIntegracionPruebas
{
    [Fact]
    public async Task Get_Root_DeberiaDevolverOkConMensajeDeApi()
    {
        await using var factory = new SeguridadWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("Seguridad API", content, StringComparison.OrdinalIgnoreCase);
    }
}
