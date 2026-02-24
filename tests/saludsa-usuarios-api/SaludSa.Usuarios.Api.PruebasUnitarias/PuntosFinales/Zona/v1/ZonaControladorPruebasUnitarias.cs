using Moq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Api.PuntosFinales.Zona.v1;

namespace SaludSa.Usuarios.Api.PruebasUnitarias.PuntosFinales.Zona.v1;

/// <summary>
/// Pruebas unitarias para ZonaControlador.
/// </summary>
public class ZonaControladorPruebasUnitarias
{
    private readonly Mock<IObtenerJerarquiaZonasCasoDeUso> _mockObtenerJerarquiaZonas;
    private readonly Mock<IObtenerZonaPorIdCasoDeUso> _mockObtenerZonaPorId;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ZonaControlador _controlador;

    public ZonaControladorPruebasUnitarias()
    {
        _mockObtenerJerarquiaZonas = new Mock<IObtenerJerarquiaZonasCasoDeUso>();
        _mockObtenerZonaPorId = new Mock<IObtenerZonaPorIdCasoDeUso>();
        _mockLogger = new Mock<ILoggerPort>();
        _controlador = new ZonaControlador(
            _mockObtenerJerarquiaZonas.Object,
            _mockObtenerZonaPorId.Object,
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
    public async Task ObtenerJerarquiaZonas_Exitoso_DeberiaRetornarOk()
    {
        var idCompania = Guid.NewGuid();
        var respuesta = new JerarquiaZonasRespuesta(idCompania, new List<JerarquiaZonaDto>());
        _mockObtenerJerarquiaZonas
            .Setup(c => c.EjecutarAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerJerarquiaZonas(idCompania, default);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuestaApi = Assert.IsType<SaludSa.Compartido.Aplicacion.Contratos.RespuestaApi<JerarquiaZonasRespuesta>>(okResult.Value);
        Assert.Equal(200, respuestaApi.Resultado.Codigo);
    }

    [Fact]
    public async Task ObtenerJerarquiaZonas_SinIdCompaniaEnRutaNiToken_DeberiaRetornarBadRequest()
    {
        var controladorSinCompania = new ZonaControlador(
            _mockObtenerJerarquiaZonas.Object,
            _mockObtenerZonaPorId.Object,
            _mockLogger.Object);
        controladorSinCompania.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(new List<Claim> { new Claim("sub", Guid.NewGuid().ToString()) }, "Test")) }
        };

        var resultado = await controladorSinCompania.ObtenerJerarquiaZonas(null, default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task ObtenerZonaPorId_Exitoso_DeberiaRetornarOk()
    {
        var idZona = Guid.NewGuid();
        var respuesta = new ZonaDetalleDto(
            IdZona: idZona,
            IdCompania: Guid.NewGuid(),
            IdZonaPadre: null,
            TipoZona: "Tipo",
            NombreZona: "Zona",
            RutaZona: "Ruta",
            Nivel: 1,
            Activo: true);
        _mockObtenerZonaPorId
            .Setup(c => c.EjecutarAsync(idZona, It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerZonaPorId(idZona, default);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuestaApi = Assert.IsType<SaludSa.Compartido.Aplicacion.Contratos.RespuestaApi<ZonaDetalleDto>>(okResult.Value);
        Assert.Equal(200, respuestaApi.Resultado.Codigo);
        Assert.Equal(idZona, respuestaApi.Data!.IdZona);
    }

    [Fact]
    public async Task ObtenerJerarquiaZonas_ConExcepcionGenerica_DeberiaRetornarError()
    {
        var idCompania = Guid.NewGuid();
        _mockObtenerJerarquiaZonas
            .Setup(c => c.EjecutarAsync(idCompania, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error inesperado"));

        var resultado = await _controlador.ObtenerJerarquiaZonas(idCompania, default);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.True(objectResult.StatusCode >= 400);
    }

    [Fact]
    public async Task ObtenerZonaPorId_ZonaNoEncontrada_DeberiaRetornarNotFound()
    {
        var idZona = Guid.NewGuid();
        _mockObtenerZonaPorId
            .Setup(c => c.EjecutarAsync(idZona, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new EntidadNoEncontradaException("Zona", idZona));

        var resultado = await _controlador.ObtenerZonaPorId(idZona, default);

        var notFound = Assert.IsType<NotFoundObjectResult>(resultado);
        Assert.NotNull(notFound.Value);
    }
}
