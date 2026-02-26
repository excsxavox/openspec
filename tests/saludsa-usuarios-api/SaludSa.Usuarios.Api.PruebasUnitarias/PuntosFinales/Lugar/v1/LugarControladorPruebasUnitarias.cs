using Moq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Api.PuntosFinales.Lugar.v1;

namespace SaludSa.Usuarios.Api.PruebasUnitarias.PuntosFinales.Lugar.v1;

/// <summary>
/// Pruebas unitarias para LugarControlador.
/// </summary>
public class LugarControladorPruebasUnitarias
{
    private readonly Mock<IObtenerJerarquiaLugaresCasoDeUso> _mockObtenerJerarquiaLugares;
    private readonly Mock<IObtenerLugarPorIdCasoDeUso> _mockObtenerLugarPorId;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly LugarControlador _controlador;

    public LugarControladorPruebasUnitarias()
    {
        _mockObtenerJerarquiaLugares = new Mock<IObtenerJerarquiaLugaresCasoDeUso>();
        _mockObtenerLugarPorId = new Mock<IObtenerLugarPorIdCasoDeUso>();
        _mockLogger = new Mock<ILoggerPort>();
        _controlador = new LugarControlador(
            _mockObtenerJerarquiaLugares.Object,
            _mockObtenerLugarPorId.Object,
            _mockLogger.Object);
        var claims = new List<Claim>
        {
            new Claim("sub", Guid.NewGuid().ToString()),
            new Claim("id_compania", Guid.NewGuid().ToString())
        };
        _controlador.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test")) }
        };
    }

    [Fact]
    public async Task ObtenerJerarquiaLugares_Exitoso_DeberiaRetornarOk()
    {
        var idCompania = Guid.NewGuid();
        var respuesta = new JerarquiaLugaresRespuesta(idCompania, null, new List<JerarquiaLugarDto>(), new List<JerarquiaZonaDto>());
        _mockObtenerJerarquiaLugares
            .Setup(c => c.EjecutarAsync(idCompania, It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerJerarquiaLugares(idCompania, filtrarPorUsuario: false, default);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuestaApi = Assert.IsType<SaludSa.Compartido.Aplicacion.Contratos.RespuestaApi<JerarquiaLugaresRespuesta>>(okResult.Value);
        Assert.Equal(200, respuestaApi.Resultado.Codigo);
    }

    [Fact]
    public async Task ObtenerJerarquiaLugares_ConFiltrarPorUsuarioTrue_DeberiaPasarIdUsuarioAlCasoDeUso()
    {
        var idCompania = Guid.NewGuid();
        var idUsuario = Guid.NewGuid();
        var claims = new List<Claim>
        {
            new Claim("sub", idUsuario.ToString()),
            new Claim("id_compania", idCompania.ToString())
        };
        _controlador.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test")) }
        };
        var respuesta = new JerarquiaLugaresRespuesta(idCompania, null, new List<JerarquiaLugarDto>(), new List<JerarquiaZonaDto>());
        _mockObtenerJerarquiaLugares
            .Setup(c => c.EjecutarAsync(idCompania, idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerJerarquiaLugares(idCompania, filtrarPorUsuario: true, default);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        _mockObtenerJerarquiaLugares.Verify(
            c => c.EjecutarAsync(idCompania, idUsuario, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerJerarquiaLugares_SinIdCompaniaEnRutaNiToken_DeberiaRetornarBadRequest()
    {
        var controladorSinCompania = new LugarControlador(
            _mockObtenerJerarquiaLugares.Object,
            _mockObtenerLugarPorId.Object,
            _mockLogger.Object);
        controladorSinCompania.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(new List<Claim> { new Claim("sub", Guid.NewGuid().ToString()) }, "Test")) }
        };

        var resultado = await controladorSinCompania.ObtenerJerarquiaLugares(null, default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task ObtenerLugarPorId_Exitoso_DeberiaRetornarOk()
    {
        var idLugar = Guid.NewGuid();
        var respuesta = new LugarDetalleDto(
            IdLugar: idLugar,
            IdCompania: Guid.NewGuid(),
            IdZona: Guid.NewGuid(),
            IdLugarPadre: null,
            CodigoLugar: "COD",
            NombreLugar: "Lugar",
            Activo: true,
            IdAffinity: null);
        _mockObtenerLugarPorId
            .Setup(c => c.EjecutarAsync(idLugar, It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerLugarPorId(idLugar, default);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuestaApi = Assert.IsType<SaludSa.Compartido.Aplicacion.Contratos.RespuestaApi<LugarDetalleDto>>(okResult.Value);
        Assert.Equal(200, respuestaApi.Resultado.Codigo);
        Assert.Equal(idLugar, respuestaApi.Data!.IdLugar);
    }

    [Fact]
    public async Task ObtenerJerarquiaLugares_ConExcepcionGenerica_DeberiaRetornarError()
    {
        var idCompania = Guid.NewGuid();
        _mockObtenerJerarquiaLugares
            .Setup(c => c.EjecutarAsync(idCompania, It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error inesperado"));

        var resultado = await _controlador.ObtenerJerarquiaLugares(idCompania, default);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.True(objectResult.StatusCode >= 400);
    }

    [Fact]
    public async Task ObtenerLugarPorId_LugarNoEncontrado_DeberiaRetornarNotFound()
    {
        var idLugar = Guid.NewGuid();
        _mockObtenerLugarPorId
            .Setup(c => c.EjecutarAsync(idLugar, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new EntidadNoEncontradaException("Lugar", idLugar));

        var resultado = await _controlador.ObtenerLugarPorId(idLugar, default);

        var notFound = Assert.IsType<NotFoundObjectResult>(resultado);
        Assert.NotNull(notFound.Value);
    }

    [Fact]
    public async Task ObtenerJerarquiaLugares_CasoDeUsoLanzaArgumentException_DeberiaRetornarBadRequest()
    {
        var idCompania = Guid.NewGuid();
        _mockObtenerJerarquiaLugares
            .Setup(c => c.EjecutarAsync(idCompania, It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException("IdCompania inválido"));

        var resultado = await _controlador.ObtenerJerarquiaLugares(idCompania, default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

}
