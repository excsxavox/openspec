using Moq;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Autenticacion.Infraestructura.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Infraestructura.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ConstruitorUrlOAuthServicio"/>.
/// </summary>
public class ConstruitorUrlOAuthServicioPruebasUnitarias
{
    /// <summary>
    /// Tipo 1 (interno) debe generar URL de login.microsoftonline.com con parámetros esperados.
    /// </summary>
    [Fact]
    public void ConstruirUrl_UsuarioInterno_DebeIncluirTenantYCliente()
    {
        var proveedor = new Mock<IProveedorConfiguracionOAuth>();
        proveedor.Setup(p => p.ObtenerConfiguracionInternaAsync())
            .ReturnsAsync(new ConfiguracionOAuthInterno(
                "tenant-guid",
                "cliente-id",
                "secreto",
                "https://app/cb",
                "https://token",
                "https://userinfo"));
        var logger = new Mock<ILoggerPort>();
        var servicio = new ConstruitorUrlOAuthServicio(proveedor.Object, logger.Object);

        var url = servicio.ConstruirUrl(1, "st-1", "nc-1", "challenge-abc", "hint@test.com");

        Assert.Contains("https://login.microsoftonline.com/tenant-guid/oauth2/v2.0/authorize", url, StringComparison.Ordinal);
        Assert.Contains("client_id=cliente-id", url);
        Assert.Contains("redirect_uri=https%3A%2F%2Fapp%2Fcb", url);
        Assert.Contains("state=st-1", url);
        Assert.Contains("nonce=nc-1", url);
        Assert.Contains("code_challenge=challenge-abc", url);
        Assert.Contains("login_hint=hint%40test.com", url);
        proveedor.Verify(p => p.ObtenerConfiguracionExternaAsync(), Times.Never);
    }

    /// <summary>
    /// Tipo 2 (externo) debe usar host CIAM y scope openid.
    /// </summary>
    [Fact]
    public void ConstruirUrl_UsuarioExterno_DebeUsarCiamLogin()
    {
        var proveedor = new Mock<IProveedorConfiguracionOAuth>();
        proveedor.Setup(p => p.ObtenerConfiguracionExternaAsync())
            .ReturnsAsync(new ConfiguracionOAuthExterno(
                "miempresa",
                "tid-ext",
                "pol",
                "cid-ext",
                "sec",
                "https://ext/cb",
                "https://tok",
                "https://ui"));
        var servicio = new ConstruitorUrlOAuthServicio(proveedor.Object, new Mock<ILoggerPort>().Object);

        var url = servicio.ConstruirUrl(2, "s", "n", null, null);

        Assert.Contains("https://miempresa.ciamlogin.com/tid-ext/oauth2/v2.0/authorize", url, StringComparison.Ordinal);
        Assert.Contains("scope=openid", url);
        Assert.Contains("prompt=login", url);
        proveedor.Verify(p => p.ObtenerConfiguracionInternaAsync(), Times.Never);
    }

    /// <summary>
    /// Tipo distinto de 1 o 2 debe lanzar <see cref="ValidacionDominioException"/> tras registrar error.
    /// </summary>
    [Fact]
    public void ConstruirUrl_TipoInvalido_DebeLanzarValidacionDominioException()
    {
        var proveedor = new Mock<IProveedorConfiguracionOAuth>();
        var logger = new Mock<ILoggerPort>();
        var servicio = new ConstruitorUrlOAuthServicio(proveedor.Object, logger.Object);

        var ex = Assert.Throws<ValidacionDominioException>(() => servicio.ConstruirUrl(99, "a", "b"));

        Assert.Contains("tipo", ex.Message, StringComparison.OrdinalIgnoreCase);
        logger.Verify(l => l.Error(It.IsAny<string>(), It.IsAny<Exception>()), Times.Once);
    }
}
