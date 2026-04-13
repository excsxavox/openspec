using System.Net;

namespace SaludSa.Usuarios.Api.PruebasIntegracion;

/// <summary>
/// Pruebas de integración básicas para la API de Usuarios.
/// </summary>
public class UsuariosIntegracionPruebas
{
    /// <summary>
    /// La raíz debe responder sin autenticación y exponer el identificador de la API.
    /// </summary>
    [Fact]
    public async Task Get_Root_DeberiaDevolverOkConMensajeDeApi()
    {
        await using var factory = new UsuariosWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("Usuarios API", content, StringComparison.OrdinalIgnoreCase);
    }
}
