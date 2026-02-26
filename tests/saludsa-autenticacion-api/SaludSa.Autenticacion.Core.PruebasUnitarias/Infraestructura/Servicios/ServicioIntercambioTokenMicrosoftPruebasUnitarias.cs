using Moq;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Autenticacion.Infraestructura.Servicios;
using Xunit;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Infraestructura.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioIntercambioTokenMicrosoft"/>.
/// </summary>
public class ServicioIntercambioTokenMicrosoftPruebasUnitarias
{
    [Fact]
    public async Task ObtenerInfoUsuarioAsync_CuandoEsExterno_DeberiaRetornarPlaceholderSinLlamarGraph()
    {
        var proveedor = new Mock<IProveedorConfiguracionOAuth>();
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient("MicrosoftOAuth")).Returns(new HttpClient());

        var servicio = new ServicioIntercambioTokenMicrosoft(proveedor.Object, factory.Object);

        var resultado = await servicio.ObtenerInfoUsuarioAsync("token-fake", esInterno: false);

        Assert.NotNull(resultado);
        Assert.Equal(string.Empty, resultado.Correo);
        Assert.Equal(string.Empty, resultado.NombreCompleto);
        Assert.Equal(string.Empty, resultado.IdExterno);
        proveedor.Verify(
            p => p.ObtenerConfiguracionInternaAsync(),
            Times.Never);
    }
}
