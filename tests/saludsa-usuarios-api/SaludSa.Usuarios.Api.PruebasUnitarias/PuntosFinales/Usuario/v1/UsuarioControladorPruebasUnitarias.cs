using Moq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso.Helpers;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1;

namespace SaludSa.Usuarios.Api.PruebasUnitarias.PuntosFinales.Usuario.v1;

/// <summary>
/// Pruebas unitarias para el endpoint ObtenerPorPerfilYLugares del controlador UsuarioConsultaControlador
/// </summary>
public class UsuarioControladorPruebasUnitarias
{
    private readonly Mock<IUsuarioRepositorio> _mockUsuarioRepositorio;
    private readonly Mock<IServicioPerfilUsuario> _mockServicioPerfilUsuario;
    private readonly ListarUsuariosCasoDeUso _listarUsuariosCasoDeUso;
    private readonly ObtenerUsuarioCasoDeUso _obtenerUsuarioCasoDeUso;
    private readonly Mock<IObtenerUsuariosPorLugaresCasoDeUso> _mockObtenerUsuariosPorLugaresCasoDeUso;
    private readonly Mock<IObtenerUsuariosPorPerfilYLugaresCasoDeUso> _mockObtenerUsuariosPorPerfilYLugaresCasoDeUso;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IAuditoriaPort> _mockAuditoria;
    private readonly ObtenerLugarPorIdAffinityCasoDeUso _obtenerLugarPorIdAffinityCasoDeUso;
    private readonly UsuarioConsultaControlador _controlador;

    public UsuarioControladorPruebasUnitarias()
    {
        _mockUsuarioRepositorio = new Mock<IUsuarioRepositorio>();
        _mockServicioPerfilUsuario = new Mock<IServicioPerfilUsuario>();
        _mockObtenerUsuariosPorLugaresCasoDeUso = new Mock<IObtenerUsuariosPorLugaresCasoDeUso>();
        _mockObtenerUsuariosPorPerfilYLugaresCasoDeUso = new Mock<IObtenerUsuariosPorPerfilYLugaresCasoDeUso>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockAuditoria = new Mock<IAuditoriaPort>();

        // Crear instancias reales de los casos de uso con mocks de sus dependencias
        _listarUsuariosCasoDeUso = new ListarUsuariosCasoDeUso(
            _mockUsuarioRepositorio.Object,
            _mockServicioPerfilUsuario.Object);
        
        var mockUsuarioZonaRepositorio = new Mock<IUsuarioZonaRepositorio>();
        var mockUsuarioLugarRepositorio = new Mock<IUsuarioLugarRepositorio>();
        var mockJerarquiaZonaRepositorio = new Mock<IJerarquiaZonaRepositorio>();
        var mockLugarRepositorio = new Mock<ILugarRepositorio>();
        var jerarquiaHelper = new JerarquiaHelper(
            mockJerarquiaZonaRepositorio.Object,
            mockLugarRepositorio.Object);
        
        _obtenerUsuarioCasoDeUso = new ObtenerUsuarioCasoDeUso(
            _mockUsuarioRepositorio.Object,
            mockUsuarioZonaRepositorio.Object,
            mockUsuarioLugarRepositorio.Object,
            _mockServicioPerfilUsuario.Object,
            jerarquiaHelper);

        _obtenerLugarPorIdAffinityCasoDeUso = new ObtenerLugarPorIdAffinityCasoDeUso(
            mockLugarRepositorio.Object,
            _mockLogger.Object);

        _controlador = new UsuarioConsultaControlador(
            _listarUsuariosCasoDeUso,
            _obtenerUsuarioCasoDeUso,
            _mockObtenerUsuariosPorLugaresCasoDeUso.Object,
            _mockObtenerUsuariosPorPerfilYLugaresCasoDeUso.Object,
            _obtenerLugarPorIdAffinityCasoDeUso,
            _mockLogger.Object,
            _mockAuditoria.Object);

        // Configurar contexto HTTP con usuario autenticado
        var claims = new List<Claim>
        {
            new Claim("sub", Guid.NewGuid().ToString())
        };
        var identity = new ClaimsIdentity(claims, "TestAuthType");
        var claimsPrincipal = new ClaimsPrincipal(identity);
        _controlador.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = claimsPrincipal
            }
        };
    }

    [Fact]
    public async Task ObtenerPorPerfilYLugares_Exitoso_DeberiaRetornarOk()
    {
        // Arrange
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var idLugaresGuid = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };
        var idLugares = idLugaresGuid.ConvertAll(g => g.ToString());
        var idUsuarioAutenticado = Guid.Parse(_controlador.ControllerContext.HttpContext.User.FindFirst("sub")!.Value);

        var usuariosEsperados = new List<UsuarioJerarquiaRespuesta>
        {
            new UsuarioJerarquiaRespuesta(
                IdUsuario: Guid.NewGuid(),
                IdAffinity: 1,
                Nombres: "Usuario",
                Apellidos: "Uno"),
            new UsuarioJerarquiaRespuesta(
                IdUsuario: Guid.NewGuid(),
                IdAffinity: 2,
                Nombres: "Usuario",
                Apellidos: "Dos")
        };

        _mockObtenerUsuariosPorPerfilYLugaresCasoDeUso
            .Setup(c => c.EjecutarAsync(
                idUsuarioAutenticado,
                It.Is<ObtenerUsuariosPorPerfilYLugaresSolicitud>(s =>
                    s.IdCompania == idCompania &&
                    s.IdPerfiles != null && s.IdPerfiles.Count == 1 && s.IdPerfiles[0] == idPerfil &&
                    s.IdLugares.Count == idLugaresGuid.Count),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuariosEsperados);

        // Act
        var resultado = await _controlador.ObtenerPorPerfilYLugares(
            idCompania,
            new List<Guid> { idPerfil },
            idLugares);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<List<UsuarioJerarquiaRespuesta>>>(okResult.Value);
        Assert.NotNull(respuesta);
        Assert.Equal(200, respuesta.Resultado.Codigo);
        Assert.NotNull(respuesta.Data);
        Assert.Equal(2, respuesta.Data.Count);
    }

    [Fact]
    public async Task ObtenerPorPerfilYLugares_ConIdPerfilVacio_DeberiaRetornarBadRequest()
    {
        // Arrange
        var idCompania = Guid.NewGuid();
        var idLugares = new List<string> { Guid.NewGuid().ToString() };

        // Act
        var resultado = await _controlador.ObtenerPorPerfilYLugares(
            idCompania,
            new List<Guid>(), // Lista vacía para simular idPerfil inválido
            idLugares);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi>(badRequestResult.Value);
        Assert.NotNull(respuesta);
        Assert.True(respuesta.Resultado.Codigo >= 400);
        _mockObtenerUsuariosPorPerfilYLugaresCasoDeUso.Verify(
            c => c.EjecutarAsync(
                It.IsAny<Guid>(),
                It.IsAny<ObtenerUsuariosPorPerfilYLugaresSolicitud>(),
                It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ObtenerPorPerfilYLugares_ConIdCompaniaNull_DeberiaUsarIdCompaniaDelToken()
    {
        // Arrange
        var idPerfil = Guid.NewGuid();
        var idLugares = new List<string> { Guid.NewGuid().ToString() };
        var idUsuarioAutenticado = Guid.Parse(_controlador.ControllerContext.HttpContext.User.FindFirst("sub")!.Value);

        var usuariosEsperados = new List<UsuarioJerarquiaRespuesta>();

        _mockObtenerUsuariosPorPerfilYLugaresCasoDeUso
            .Setup(c => c.EjecutarAsync(
                idUsuarioAutenticado,
                It.Is<ObtenerUsuariosPorPerfilYLugaresSolicitud>(s =>
                    s.IdCompania == null &&
                    s.IdPerfiles != null && s.IdPerfiles.Count == 1 && s.IdPerfiles[0] == idPerfil &&
                    s.IdLugares.Count == 1),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuariosEsperados);

        // Act
        var resultado = await _controlador.ObtenerPorPerfilYLugares(
            null,
            new List<Guid> { idPerfil },
            idLugares);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<List<UsuarioJerarquiaRespuesta>>>(okResult.Value);
        Assert.NotNull(respuesta);
        Assert.Equal(200, respuesta.Resultado.Codigo);
    }

    [Fact]
    public async Task ObtenerPorPerfilYLugares_ConExcepcionInvalidOperation_DeberiaRetornarBadRequest()
    {
        // Arrange
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var idLugares = new List<string> { Guid.NewGuid().ToString() };
        var idUsuarioAutenticado = Guid.Parse(_controlador.ControllerContext.HttpContext.User.FindFirst("sub")!.Value);
        var excepcion = new InvalidOperationException("Error de operación");

        _mockObtenerUsuariosPorPerfilYLugaresCasoDeUso
            .Setup(c => c.EjecutarAsync(
                idUsuarioAutenticado,
                It.IsAny<ObtenerUsuariosPorPerfilYLugaresSolicitud>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        // Act
        var resultado = await _controlador.ObtenerPorPerfilYLugares(
            idCompania,
            new List<Guid> { idPerfil },
            idLugares);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi>(badRequestResult.Value);
        Assert.NotNull(respuesta);
        Assert.True(respuesta.Resultado.Codigo >= 400);
        _mockLogger.Verify(l => l.Error(
            It.Is<string>(s => s.Contains("Error de operación al obtener usuarios por perfil y lugares")),
            It.IsAny<InvalidOperationException>()), Times.Once);
    }

    [Fact]
    public async Task ObtenerPorPerfilYLugares_ConExcepcionGenerica_DeberiaRetornarError()
    {
        // Arrange
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var idLugares = new List<string> { Guid.NewGuid().ToString() };
        var idUsuarioAutenticado = Guid.Parse(_controlador.ControllerContext.HttpContext.User.FindFirst("sub")!.Value);
        var excepcion = new Exception("Error inesperado");

        _mockObtenerUsuariosPorPerfilYLugaresCasoDeUso
            .Setup(c => c.EjecutarAsync(
                idUsuarioAutenticado,
                It.IsAny<ObtenerUsuariosPorPerfilYLugaresSolicitud>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        // Act
        var resultado = await _controlador.ObtenerPorPerfilYLugares(
            idCompania,
            new List<Guid> { idPerfil },
            idLugares);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.True(objectResult.StatusCode >= 400);
        _mockLogger.Verify(l => l.Error(
            "Error al obtener usuarios por perfil y lugares",
            It.IsAny<Exception>()), Times.Once);
    }

    [Fact]
    public async Task Listar_Exitoso_DeberiaRetornarOk()
    {
        var solicitud = new ListarUsuariosSolicitud(
            IdCompania: Guid.NewGuid(),
            Page: 1,
            PageSize: 10);

        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerConPaginacionAsync(It.IsAny<ObtenerUsuariosOpciones>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario>(), 0));

        var resultado = await _controlador.Listar(solicitud, null);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<UsuariosPaginadosRespuesta>>(okResult.Value);
        Assert.NotNull(respuesta);
        Assert.Equal(200, respuesta.Resultado.Codigo);
        Assert.NotNull(respuesta.Data);
        Assert.Equal(0, respuesta.Data.TotalRegistros);
    }

    [Fact]
    public async Task Listar_PageMenorAUno_DeberiaRetornarBadRequest()
    {
        var solicitud = new ListarUsuariosSolicitud(
            IdCompania: Guid.NewGuid(),
            Page: 0,
            PageSize: 10);

        var resultado = await _controlador.Listar(solicitud, null);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.True(respuesta.Resultado.Codigo >= 400);
    }

    [Fact]
    public async Task Listar_PageSizeMayorACien_DeberiaRetornarBadRequest()
    {
        var solicitud = new ListarUsuariosSolicitud(
            IdCompania: Guid.NewGuid(),
            Page: 1,
            PageSize: 101);

        var resultado = await _controlador.Listar(solicitud, null);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task Listar_IdPerfilesConGuidVacio_DeberiaRetornarBadRequest()
    {
        var solicitud = new ListarUsuariosSolicitud(
            IdCompania: Guid.NewGuid(),
            Page: 1,
            PageSize: 10,
            IdPerfiles: new List<Guid> { Guid.NewGuid(), Guid.Empty });

        var resultado = await _controlador.Listar(solicitud, null);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task Listar_ConPerfilAlias_DeberiaIncluirPerfilEnSolicitud()
    {
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var solicitud = new ListarUsuariosSolicitud(
            IdCompania: idCompania,
            Page: 1,
            PageSize: 10,
            IdPerfiles: null);

        _mockServicioPerfilUsuario
            .Setup(s => s.ObtenerUsuariosPorPerfilesAsync(It.IsAny<List<Guid>>(), idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid>());
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerConPaginacionAsync(It.IsAny<ObtenerUsuariosOpciones>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario>(), 0));

        var resultado = await _controlador.Listar(solicitud, idPerfil);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<UsuariosPaginadosRespuesta>>(okResult.Value);
        Assert.Equal(200, respuesta.Resultado.Codigo);
    }

    [Fact]
    public async Task Listar_IdCompaniaVacio_DeberiaRetornarBadRequest()
    {
        var solicitud = new ListarUsuariosSolicitud(
            IdCompania: Guid.Empty,
            Page: 1,
            PageSize: 10);

        var resultado = await _controlador.Listar(solicitud, null);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task Listar_Excepcion_DeberiaRetornarError()
    {
        var solicitud = new ListarUsuariosSolicitud(
            IdCompania: Guid.NewGuid(),
            Page: 1,
            PageSize: 10);

        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerConPaginacionAsync(It.IsAny<ObtenerUsuariosOpciones>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error inesperado"));

        var resultado = await _controlador.Listar(solicitud, null);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.True(objectResult.StatusCode >= 400);
    }

    [Fact]
    public async Task ObtenerPorId_Exitoso_DeberiaRetornarOk()
    {
        var idUsuario = Guid.NewGuid();
        var usuarioRespuesta = new UsuarioRespuesta(
            IdUsuario: idUsuario,
            Correo: "test@test.com",
            Nombre: "Nombre",
            NombreCompleto: "Nombre Apellido",
            NombreUsuario: "test",
            Apellido: "Apellido",
            Identificacion: "123",
            Tipo: TipoUsuario.Interno,
            TipoDescripcion: "Interno",
            IdCompania: Guid.NewGuid(),
            IdPerfil: null,
            Activo: true,
            FechaCreacion: DateTime.UtcNow,
            FechaModificacion: null,
            ZonaJerarquia: null,
            Lugares: new List<LugarJerarquiaDto>(),
            TipoIdentificacion: null,
            CodigoIdentificacion: null,
            IdAffinity: null);

        var mockObtenerUsuario = new Mock<IObtenerUsuarioCasoDeUso>();
        mockObtenerUsuario
            .Setup(c => c.EjecutarAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioRespuesta);

        var controladorConMock = new UsuarioConsultaControlador(
            _listarUsuariosCasoDeUso,
            mockObtenerUsuario.Object,
            _mockObtenerUsuariosPorLugaresCasoDeUso.Object,
            _mockObtenerUsuariosPorPerfilYLugaresCasoDeUso.Object,
            _obtenerLugarPorIdAffinityCasoDeUso,
            _mockLogger.Object,
            _mockAuditoria.Object);
        controladorConMock.ControllerContext = _controlador.ControllerContext;

        var resultado = await controladorConMock.ObtenerPorId(idUsuario, default);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<UsuarioRespuesta>>(okResult.Value);
        Assert.Equal(200, respuesta.Resultado.Codigo);
        Assert.Equal(idUsuario, respuesta.Data!.IdUsuario);
    }

    [Fact]
    public async Task ObtenerPorId_UsuarioNoEncontrado_DeberiaRetornarNotFound()
    {
        var idUsuario = Guid.NewGuid();
        var mockObtenerUsuario = new Mock<IObtenerUsuarioCasoDeUso>();
        mockObtenerUsuario
            .Setup(c => c.EjecutarAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UsuarioNoEncontradoException(idUsuario));

        var controladorConMock = new UsuarioConsultaControlador(
            _listarUsuariosCasoDeUso,
            mockObtenerUsuario.Object,
            _mockObtenerUsuariosPorLugaresCasoDeUso.Object,
            _mockObtenerUsuariosPorPerfilYLugaresCasoDeUso.Object,
            _obtenerLugarPorIdAffinityCasoDeUso,
            _mockLogger.Object,
            _mockAuditoria.Object);
        controladorConMock.ControllerContext = _controlador.ControllerContext;

        var resultado = await controladorConMock.ObtenerPorId(idUsuario, default);

        var notFound = Assert.IsType<NotFoundObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi>(notFound.Value);
        Assert.Equal(404, respuesta.Resultado.Codigo);
    }

    [Fact]
    public async Task ObtenerPorId_Excepcion_DeberiaRetornarError()
    {
        var idUsuario = Guid.NewGuid();
        var mockObtenerUsuario = new Mock<IObtenerUsuarioCasoDeUso>();
        mockObtenerUsuario
            .Setup(c => c.EjecutarAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error inesperado"));

        var controladorConMock = new UsuarioConsultaControlador(
            _listarUsuariosCasoDeUso,
            mockObtenerUsuario.Object,
            _mockObtenerUsuariosPorLugaresCasoDeUso.Object,
            _mockObtenerUsuariosPorPerfilYLugaresCasoDeUso.Object,
            _obtenerLugarPorIdAffinityCasoDeUso,
            _mockLogger.Object,
            _mockAuditoria.Object);
        controladorConMock.ControllerContext = _controlador.ControllerContext;

        var resultado = await controladorConMock.ObtenerPorId(idUsuario, default);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.True(objectResult.StatusCode >= 400);
    }

    [Fact]
    public async Task ObtenerPorJerarquia_Exitoso_DeberiaRetornarOk()
    {
        var idCompania = Guid.NewGuid();
        var idLugares = new List<Guid> { Guid.NewGuid() };
        var usuariosEsperados = new List<UsuarioJerarquiaRespuesta>
        {
            new UsuarioJerarquiaRespuesta(Guid.NewGuid(), 1, "Nombre", "Apellido")
        };

        _mockObtenerUsuariosPorLugaresCasoDeUso
            .Setup(c => c.EjecutarAsync(
                It.IsAny<Guid>(),
                It.IsAny<ObtenerUsuariosPorLugaresSolicitud>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuariosEsperados);

        var resultado = await _controlador.ObtenerPorJerarquia(idCompania, idLugares);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<List<UsuarioJerarquiaRespuesta>>>(okResult.Value);
        Assert.Equal(200, respuesta.Resultado.Codigo);
        Assert.Single(respuesta.Data!);
    }

    [Fact]
    public async Task ObtenerPorJerarquia_InvalidOperation_DeberiaRetornarBadRequest()
    {
        _mockObtenerUsuariosPorLugaresCasoDeUso
            .Setup(c => c.EjecutarAsync(
                It.IsAny<Guid>(),
                It.IsAny<ObtenerUsuariosPorLugaresSolicitud>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Token inválido"));

        var resultado = await _controlador.ObtenerPorJerarquia(null, new List<Guid>());

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task ObtenerPorJerarquia_Excepcion_DeberiaRetornarError()
    {
        _mockObtenerUsuariosPorLugaresCasoDeUso
            .Setup(c => c.EjecutarAsync(
                It.IsAny<Guid>(),
                It.IsAny<ObtenerUsuariosPorLugaresSolicitud>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error inesperado"));

        var resultado = await _controlador.ObtenerPorJerarquia(Guid.NewGuid(), new List<Guid>());

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.True(objectResult.StatusCode >= 400);
    }
}
