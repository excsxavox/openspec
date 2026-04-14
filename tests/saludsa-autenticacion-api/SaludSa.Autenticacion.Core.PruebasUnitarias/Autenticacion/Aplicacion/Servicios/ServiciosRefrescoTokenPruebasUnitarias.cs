using Moq;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Servicios;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Autenticacion.Aplicacion.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServiciosRefrescoToken"/>.
/// </summary>
public class ServiciosRefrescoTokenPruebasUnitarias
{
    /// <summary>
    /// El agregador debe exponer las mismas instancias inyectadas en el constructor.
    /// </summary>
    [Fact]
    public void Constructor_DebeExponerDependenciasInyectadas()
    {
        var estadoOAuth = new Mock<IServicioEstadoOAuth>().Object;
        var generador = new Mock<IServicioGeneradorToken>().Object;
        var clientes = new Mock<IServicioClienteUsuarios>().Object;
        var refresh = new Mock<IRefreshTokenRepositorio>().Object;
        var sesion = new Mock<ISesionRepositorio>().Object;
        var historial = new Mock<IUsuarioHistorialAccesoRepositorio>().Object;
        var proveedor = new Mock<IProveedorConfiguracionJwt>().Object;

        var sut = new ServiciosRefrescoToken(
            estadoOAuth,
            generador,
            clientes,
            refresh,
            sesion,
            historial,
            proveedor);

        Assert.Same(estadoOAuth, sut.ServicioEstadoOAuth);
        Assert.Same(generador, sut.ServicioGeneradorToken);
        Assert.Same(clientes, sut.ServicioClienteUsuarios);
        Assert.Same(refresh, sut.RepositorioTokenRefresco);
        Assert.Same(sesion, sut.RepositorioSesion);
        Assert.Same(historial, sut.RepositorioHistorialAccesoUsuario);
        Assert.Same(proveedor, sut.ProveedorJwt);
    }
}
