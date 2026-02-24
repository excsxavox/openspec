using Moq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Security.Claims;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso.Helpers;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Aplicacion.Contratos;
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
            mockJerarquiaZonaRepositorio.Object,
            mockLugarRepositorio.Object,
            _mockServicioPerfilUsuario.Object,
            jerarquiaHelper);

        var mockLoggerLugar = new Mock<ILogger<ObtenerLugarPorIdAffinityCasoDeUso>>();
        var obtenerLugarPorIdAffinityCasoDeUso = new ObtenerLugarPorIdAffinityCasoDeUso(
            mockLugarRepositorio.Object,
            mockLoggerLugar.Object);

        _controlador = new UsuarioConsultaControlador(
            _listarUsuariosCasoDeUso,
            _obtenerUsuarioCasoDeUso,
            _mockObtenerUsuariosPorLugaresCasoDeUso.Object,
            _mockObtenerUsuariosPorPerfilYLugaresCasoDeUso.Object,
            obtenerLugarPorIdAffinityCasoDeUso,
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
                    s.IdPerfil == idPerfil &&
                    s.IdLugares.Count == idLugaresGuid.Count),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuariosEsperados);

        // Act
        var resultado = await _controlador.ObtenerPorPerfilYLugares(
            idCompania,
            idPerfil,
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
            Guid.Empty,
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
                    s.IdPerfil == idPerfil &&
                    s.IdLugares.Count == 1),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuariosEsperados);

        // Act
        var resultado = await _controlador.ObtenerPorPerfilYLugares(
            null,
            idPerfil,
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
            idPerfil,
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
            idPerfil,
            idLugares);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.True(objectResult.StatusCode >= 400);
        _mockLogger.Verify(l => l.Error(
            "Error al obtener usuarios por perfil y lugares",
            It.IsAny<Exception>()), Times.Once);
    }
}
