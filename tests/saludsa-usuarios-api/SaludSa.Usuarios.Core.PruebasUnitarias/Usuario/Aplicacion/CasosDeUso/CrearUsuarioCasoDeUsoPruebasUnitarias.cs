using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso.Helpers;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="CrearUsuarioCasoDeUso"/>.
/// </summary>
public class CrearUsuarioCasoDeUsoPruebasUnitarias
{
    [Fact]
    public void Constructor_ConDatosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearUsuarioCasoDeUso(null!));

        Assert.Equal("datos", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConComandoNull_DeberiaLanzarArgumentNullException()
    {
        var datos = CrearDatosMinimos();
        var casoDeUso = new CrearUsuarioCasoDeUso(datos);

        var ex = await Assert.ThrowsAsync<ArgumentNullException>(() =>
            casoDeUso.EjecutarAsync((CrearUsuarioComando)null!));

        Assert.Equal("comando", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConSolicitudNull_DeberiaLanzarArgumentNullException()
    {
        var datos = CrearDatosMinimos();
        var casoDeUso = new CrearUsuarioCasoDeUso(datos);

        var ex = await Assert.ThrowsAsync<ArgumentNullException>(() =>
            casoDeUso.EjecutarAsync((CrearUsuarioSolicitud)null!));

        Assert.Equal("solicitud", ex.ParamName);
    }

    private static DatosCrearUsuarioCasoDeUso CrearDatosMinimos()
    {
        var mockUsuario = new Mock<IUsuarioRepositorio>();
        var mockCompania = new Mock<ICompaniaRepositorio>();
        var mockCompaniaNegocio = new Mock<ICompaniaNegocioRepositorio>();
        var mockZona = new Mock<IJerarquiaZonaRepositorio>();
        var mockLugar = new Mock<ILugarRepositorio>();
        var mockUsuarioZona = new Mock<IUsuarioZonaRepositorio>();
        var mockUsuarioLugar = new Mock<IUsuarioLugarRepositorio>();
        var mockHash = new Mock<IServicioHash>();
        var mockPerfil = new Mock<IServicioPerfilUsuario>();
        var mockExternalEntra = new Mock<IServicioExternalEntraId>();
        var mockInternalEntra = new Mock<IServicioInternalEntraId>();
        var mockLogger = new Mock<ILoggerPort>();
        var jerarquiaHelper = new JerarquiaHelper(mockZona.Object, mockLugar.Object);

        return new DatosCrearUsuarioCasoDeUso(
            mockUsuario.Object,
            mockCompania.Object,
            mockCompaniaNegocio.Object,
            mockZona.Object,
            mockLugar.Object,
            mockUsuarioZona.Object,
            mockUsuarioLugar.Object,
            mockHash.Object,
            mockPerfil.Object,
            mockExternalEntra.Object,
            mockInternalEntra.Object,
            mockLogger.Object,
            jerarquiaHelper);
    }
}
