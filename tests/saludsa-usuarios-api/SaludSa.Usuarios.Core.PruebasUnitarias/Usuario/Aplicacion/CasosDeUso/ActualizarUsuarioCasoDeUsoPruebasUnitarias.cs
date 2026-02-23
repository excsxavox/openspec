using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso.Helpers;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ActualizarUsuarioCasoDeUso"/>.
/// </summary>
public class ActualizarUsuarioCasoDeUsoPruebasUnitarias
{
    [Fact]
    public void Constructor_ConDatosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarUsuarioCasoDeUso(null!));

        Assert.Equal("datos", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConUsuarioNoEncontrado_DeberiaLanzarUsuarioNoEncontradoException()
    {
        var idUsuario = Guid.NewGuid();
        var mockUsuario = new Mock<IUsuarioRepositorio>();
        mockUsuario
            .Setup(r => r.ObtenerPorIdAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario?)null);
        var datos = CrearDatosMinimos(mockUsuario.Object);

        var casoDeUso = new ActualizarUsuarioCasoDeUso(datos);
        var solicitud = new ActualizarUsuarioSolicitud(
            IdUsuario: idUsuario,
            Nombres: "Nombre",
            Apellidos: "Apellido",
            Identificacion: "1234567890",
            Estado: true,
            IdPerfil: Guid.NewGuid(),
            IdZonaJerarquia: null,
            Lugares: null,
            TipoIdentificacion: Guid.NewGuid(),
            CodigoIdentificacion: "CED",
            CodigoUsuario: null);

        var ex = await Assert.ThrowsAsync<UsuarioNoEncontradoException>(() =>
            casoDeUso.EjecutarAsync(solicitud));

        Assert.Contains(idUsuario.ToString(), ex.Message);
    }

    private static DatosActualizarUsuarioCasoDeUso CrearDatosMinimos(IUsuarioRepositorio? usuarioRepositorio = null)
    {
        var mockUsuario = usuarioRepositorio != null ? Mock.Get(usuarioRepositorio) : new Mock<IUsuarioRepositorio>();
        var mockZona = new Mock<IJerarquiaZonaRepositorio>();
        var mockLugar = new Mock<ILugarRepositorio>();
        var mockUsuarioZona = new Mock<IUsuarioZonaRepositorio>();
        var mockUsuarioLugar = new Mock<IUsuarioLugarRepositorio>();
        var mockPerfil = new Mock<IServicioPerfilUsuario>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockJerarquiaZona = new Mock<IJerarquiaZonaRepositorio>();
        var jerarquiaHelper = new JerarquiaHelper(mockJerarquiaZona.Object, mockLugar.Object);

        return new DatosActualizarUsuarioCasoDeUso(
            usuarioRepositorio ?? mockUsuario.Object,
            mockZona.Object,
            mockLugar.Object,
            mockUsuarioZona.Object,
            mockUsuarioLugar.Object,
            mockPerfil.Object,
            mockLogger.Object,
            jerarquiaHelper);
    }
}
