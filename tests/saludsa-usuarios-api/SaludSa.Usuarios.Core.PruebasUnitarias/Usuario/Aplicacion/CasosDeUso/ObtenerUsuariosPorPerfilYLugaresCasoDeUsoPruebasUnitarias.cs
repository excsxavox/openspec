using System.Reflection;
using Moq;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using UsuarioEntidad = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario;
using DatosUsuario = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.DatosUsuario;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerUsuariosPorPerfilYLugaresCasoDeUso"/>
/// </summary>
public class ObtenerUsuariosPorPerfilYLugaresCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IUsuarioRepositorio> _mockRepositorio;
    private readonly Mock<IServicioPerfilUsuario> _mockServicioPerfilUsuario;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerUsuariosPorPerfilYLugaresCasoDeUso _casoDeUso;

    public ObtenerUsuariosPorPerfilYLugaresCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IUsuarioRepositorio>();
        _mockServicioPerfilUsuario = new Mock<IServicioPerfilUsuario>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ObtenerUsuariosPorPerfilYLugaresCasoDeUso(
            _mockRepositorio.Object,
            _mockServicioPerfilUsuario.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerUsuariosPorPerfilYLugaresCasoDeUso(
                null!,
                _mockServicioPerfilUsuario.Object,
                _mockLogger.Object));

        Assert.Equal("usuarioRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioPerfilNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerUsuariosPorPerfilYLugaresCasoDeUso(
                _mockRepositorio.Object,
                null!,
                _mockLogger.Object));

        Assert.Equal("servicioPerfilUsuario", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerUsuariosPorPerfilYLugaresCasoDeUso(
                _mockRepositorio.Object,
                _mockServicioPerfilUsuario.Object,
                null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarUsuariosConPerfilYLugares()
    {
        // Arrange
        var idUsuarioAutenticado = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var idLugares = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };
        var solicitud = new ObtenerUsuariosPorPerfilYLugaresSolicitud(
            IdPerfiles: new List<Guid> { idPerfil },
            IdCompania: idCompania,
            IdLugares: idLugares);

        var usuarioAutenticado = new UsuarioEntidad(new DatosUsuario(
            "test@test.com",
            "Usuario",
            "Autenticado",
            TipoUsuario.Interno,
            idCompania,
            Documento: "1234567890",
            NombreUsuario: "test",
            UsuarioAuditoria: "sistema"));
        // Usar reflexión para establecer IdUsuario ya que es privado
        typeof(UsuarioEntidad).GetProperty("IdUsuario")!.SetValue(usuarioAutenticado, idUsuarioAutenticado);

        var idsUsuariosConPerfil = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };

        var usuario1 = new UsuarioEntidad(new DatosUsuario(
            "usuario1@test.com",
            "Usuario",
            "Uno",
            TipoUsuario.Interno,
            idCompania,
            Documento: "1111111111",
            NombreUsuario: "usuario1",
            UsuarioAuditoria: "sistema"));
        typeof(UsuarioEntidad).GetProperty("IdUsuario")!.SetValue(usuario1, idsUsuariosConPerfil[0]);
        typeof(UsuarioEntidad).GetProperty("IdAffinity")!.SetValue(usuario1, 1);

        var usuario2 = new UsuarioEntidad(new DatosUsuario(
            "usuario2@test.com",
            "Usuario",
            "Dos",
            TipoUsuario.Interno,
            idCompania,
            Documento: "2222222222",
            NombreUsuario: "usuario2",
            UsuarioAuditoria: "sistema"));
        typeof(UsuarioEntidad).GetProperty("IdUsuario")!.SetValue(usuario2, idsUsuariosConPerfil[1]);
        typeof(UsuarioEntidad).GetProperty("IdAffinity")!.SetValue(usuario2, 2);

        var usuarios = new List<UsuarioEntidad> { usuario1, usuario2 };

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idUsuarioAutenticado, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioAutenticado);

        _mockServicioPerfilUsuario
            .Setup(s => s.ObtenerUsuariosPorPerfilesAsync(
                It.Is<List<Guid>>(l => l.Count == 1 && l[0] == idPerfil),
                idCompania,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(idsUsuariosConPerfil);

        _mockRepositorio
            .Setup(r => r.ObtenerPorUsuariosYLugaresAsync(
                idCompania,
                idsUsuariosConPerfil,
                idLugares,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarios);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(idUsuarioAutenticado, solicitud);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(2, resultado.Count);
        Assert.Equal(idsUsuariosConPerfil[0], resultado[0].IdUsuario);
        Assert.Equal(1, resultado[0].IdAffinity);
        Assert.Equal("Usuario", resultado[0].Nombres);
        Assert.Equal("Uno", resultado[0].Apellidos);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaNull_DeberiaUsarIdCompaniaDelUsuarioAutenticado()
    {
        // Arrange
        var idUsuarioAutenticado = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var idLugares = new List<Guid> { Guid.NewGuid() };
        var solicitud = new ObtenerUsuariosPorPerfilYLugaresSolicitud(
            IdCompania: null,
            IdPerfiles: new List<Guid> { idPerfil },
            IdLugares: idLugares);

        var usuarioAutenticado = new UsuarioEntidad(new DatosUsuario(
            "test@test.com",
            "Usuario",
            "Autenticado",
            TipoUsuario.Interno,
            idCompania,
            Documento: "1234567890",
            NombreUsuario: "test",
            UsuarioAuditoria: "sistema"));
        // Usar reflexión para establecer IdUsuario ya que es privado
        typeof(UsuarioEntidad).GetProperty("IdUsuario")!.SetValue(usuarioAutenticado, idUsuarioAutenticado);

        var idsUsuariosConPerfil = new List<Guid> { Guid.NewGuid() };
        var usuarios = new List<UsuarioEntidad>();

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idUsuarioAutenticado, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioAutenticado);

        _mockServicioPerfilUsuario
            .Setup(s => s.ObtenerUsuariosPorPerfilesAsync(
                It.IsAny<List<Guid>>(),
                idCompania,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(idsUsuariosConPerfil);

        _mockRepositorio
            .Setup(r => r.ObtenerPorUsuariosYLugaresAsync(
                idCompania,
                It.IsAny<List<Guid>>(),
                It.IsAny<List<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarios);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(idUsuarioAutenticado, solicitud);

        // Assert
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockServicioPerfilUsuario.Verify(s => s.ObtenerUsuariosPorPerfilesAsync(
            It.IsAny<List<Guid>>(),
            idCompania,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConLugaresVacios_DeberiaRetornarListaVacia()
    {
        // Arrange
        var idUsuarioAutenticado = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var solicitud = new ObtenerUsuariosPorPerfilYLugaresSolicitud(
            IdPerfiles: new List<Guid> { idPerfil },
            IdCompania: idCompania,
            IdLugares: new List<Guid>());

        var usuarioAutenticado = new UsuarioEntidad(new DatosUsuario(
            "test@test.com",
            "Usuario",
            "Autenticado",
            TipoUsuario.Interno,
            idCompania,
            Documento: "1234567890",
            NombreUsuario: "test",
            UsuarioAuditoria: "sistema"));
        typeof(UsuarioEntidad).GetProperty("IdUsuario")!.SetValue(usuarioAutenticado, idUsuarioAutenticado);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idUsuarioAutenticado, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioAutenticado);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(idUsuarioAutenticado, solicitud);

        // Assert
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockServicioPerfilUsuario.Verify(s => s.ObtenerUsuariosPorPerfilesAsync(
            It.IsAny<List<Guid>>(),
            It.IsAny<Guid>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConUsuarioAutenticadoNoEncontrado_DeberiaLanzarInvalidOperationException()
    {
        // Arrange
        var idUsuarioAutenticado = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var idLugares = new List<Guid> { Guid.NewGuid() };
        var solicitud = new ObtenerUsuariosPorPerfilYLugaresSolicitud(
            IdPerfiles: new List<Guid> { idPerfil },
            IdCompania: idCompania,
            IdLugares: idLugares);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idUsuarioAutenticado, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UsuarioEntidad?)null);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(idUsuarioAutenticado, solicitud));

        Assert.Contains($"No se encontró el usuario autenticado con ID: {idUsuarioAutenticado}", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConSinUsuariosConPerfil_DeberiaRetornarListaVacia()
    {
        // Arrange
        var idUsuarioAutenticado = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var idLugares = new List<Guid> { Guid.NewGuid() };
        var solicitud = new ObtenerUsuariosPorPerfilYLugaresSolicitud(
            IdPerfiles: new List<Guid> { idPerfil },
            IdCompania: idCompania,
            IdLugares: idLugares);

        var usuarioAutenticado = new UsuarioEntidad(new DatosUsuario(
            "test@test.com",
            "Usuario",
            "Autenticado",
            TipoUsuario.Interno,
            idCompania,
            Documento: "1234567890",
            NombreUsuario: "test",
            UsuarioAuditoria: "sistema"));
        typeof(UsuarioEntidad).GetProperty("IdUsuario")!.SetValue(usuarioAutenticado, idUsuarioAutenticado);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idUsuarioAutenticado, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioAutenticado);

        _mockServicioPerfilUsuario
            .Setup(s => s.ObtenerUsuariosPorPerfilesAsync(
                It.IsAny<List<Guid>>(),
                idCompania,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid>());

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(idUsuarioAutenticado, solicitud);

        // Assert
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockRepositorio.Verify(r => r.ObtenerPorUsuariosYLugaresAsync(
            It.IsAny<Guid>(),
            It.IsAny<List<Guid>>(),
            It.IsAny<List<Guid>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaEnvolverEnInvalidOperationException()
    {
        // Arrange
        var idUsuarioAutenticado = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var idLugares = new List<Guid> { Guid.NewGuid() };
        var solicitud = new ObtenerUsuariosPorPerfilYLugaresSolicitud(
            IdPerfiles: new List<Guid> { idPerfil },
            IdCompania: idCompania,
            IdLugares: idLugares);

        var usuarioAutenticado = new UsuarioEntidad(new DatosUsuario(
            "test@test.com",
            "Usuario",
            "Autenticado",
            TipoUsuario.Interno,
            idCompania,
            Documento: "1234567890",
            NombreUsuario: "test",
            UsuarioAuditoria: "sistema"));
        typeof(UsuarioEntidad).GetProperty("IdUsuario")!.SetValue(usuarioAutenticado, idUsuarioAutenticado);

        var excepcion = new Exception("Error de conexión");

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idUsuarioAutenticado, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioAutenticado);

        _mockServicioPerfilUsuario
            .Setup(s => s.ObtenerUsuariosPorPerfilesAsync(
                It.IsAny<List<Guid>>(),
                idCompania,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(idUsuarioAutenticado, solicitud));

        Assert.Contains("Error al obtener usuarios por perfil y lugares", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
        _mockLogger.Verify(l => l.Error(
            "Error al obtener usuarios por perfil y lugares",
            excepcion), Times.Once);
    }
}
