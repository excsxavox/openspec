using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PruebasUnitarias.PuntosFinales.Incentivos.v1;

/// <summary>
/// Pruebas unitarias para <see cref="ResumenIncentivosControlador"/>.
/// </summary>
public class ResumenIncentivosControladorPruebasUnitarias
{
    private static ResumenIncentivosControlador CrearControlador(
        IConsultarReporteIncentivosCasoDeUso? casoDeUso = null,
        ILoggerPort? logger = null)
    {
        var ctrl = new ResumenIncentivosControlador(
            logger ?? Mock.Of<ILoggerPort>(),
            casoDeUso ?? Mock.Of<IConsultarReporteIncentivosCasoDeUso>())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
        return ctrl;
    }

    [Fact]
    public void Constructor_ConConsultarReporteIncentivosCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ResumenIncentivosControlador(Mock.Of<ILoggerPort>(), null!));
        Assert.Equal("consultarReporteIncentivosCasoDeUso", ex.ParamName);
    }

    [Fact]
    public async Task Consultar_ConRequestNull_DeberiaUsarRequestPorDefectoYLlamarCasoDeUso()
    {
        var respuesta = RespuestaConsultaRepositorio<Dictionary<string, object?>>.SinPaginacion(
            new List<Dictionary<string, object?>> { new() { ["k"] = "v" } });
        var mockCasoDeUso = new Mock<IConsultarReporteIncentivosCasoDeUso>();
        mockCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<ContextoReporteIncentivosDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);
        var controlador = CrearControlador(mockCasoDeUso.Object);

        var resultado = await controlador.Consultar(null, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        mockCasoDeUso.Verify(
            x => x.EjecutarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<ContextoReporteIncentivosDto>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Consultar_ConPaginacionIncompleta_SoloPagina_DeberiaRetornarBadRequest()
    {
        var request = new ConsultarReporteIncentivosRequest
        {
            CompaniaId = Guid.NewGuid().ToString(),
            CodigoIncentivo = "ResumenIncentivos",
            Pagina = 1
            // TamanoPagina no enviado
        };
        var mockCasoDeUso = new Mock<IConsultarReporteIncentivosCasoDeUso>();
        var controlador = CrearControlador(mockCasoDeUso.Object);

        var resultado = await controlador.Consultar(request, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        mockCasoDeUso.Verify(
            x => x.EjecutarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<ContextoReporteIncentivosDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Consultar_ConPaginacionIncompleta_SoloTamanoPagina_DeberiaRetornarBadRequest()
    {
        var request = new ConsultarReporteIncentivosRequest
        {
            CompaniaId = Guid.NewGuid().ToString(),
            CodigoIncentivo = "ResumenIncentivos",
            TamanoPagina = 10
            // Pagina no enviado
        };
        var mockCasoDeUso = new Mock<IConsultarReporteIncentivosCasoDeUso>();
        var controlador = CrearControlador(mockCasoDeUso.Object);

        var resultado = await controlador.Consultar(request, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        mockCasoDeUso.Verify(
            x => x.EjecutarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<ContextoReporteIncentivosDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Consultar_CuandoCasoDeUsoRetornaDatosSinPaginacion_DeberiaRetornar200ConRespuesta()
    {
        var datos = new List<Dictionary<string, object?>>
        {
            new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["vendedor"] = "V1", ["total"] = 100m }
        };
        var respuesta = RespuestaConsultaRepositorio<Dictionary<string, object?>>.SinPaginacion(datos);
        var mockCasoDeUso = new Mock<IConsultarReporteIncentivosCasoDeUso>();
        mockCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<ContextoReporteIncentivosDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);
        var controlador = CrearControlador(mockCasoDeUso.Object);
        var request = new ConsultarReporteIncentivosRequest
        {
            CompaniaId = Guid.NewGuid().ToString(),
            CodigoIncentivo = "ResumenIncentivos"
        };

        var resultado = await controlador.Consultar(request, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.Equal(200, ok.StatusCode);
        Assert.NotNull(ok.Value);
    }

    [Fact]
    public async Task Consultar_ConSoloIdCompania_DeberiaSincronizarCompaniaIdYLlamarCasoDeUsoConEseGuid()
    {
        var idCompania = Guid.NewGuid().ToString();
        var respuesta = RespuestaConsultaRepositorio<Dictionary<string, object?>>.SinPaginacion(
            new List<Dictionary<string, object?>>());
        var mockCasoDeUso = new Mock<IConsultarReporteIncentivosCasoDeUso>();
        mockCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<ContextoReporteIncentivosDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);
        var controlador = CrearControlador(mockCasoDeUso.Object);
        var request = new ConsultarReporteIncentivosRequest
        {
            CompaniaId = string.Empty,
            IdCompania = idCompania,
            CodigoIncentivo = "ResumenIncentivos"
        };

        var resultado = await controlador.Consultar(request, CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
        mockCasoDeUso.Verify(
            x => x.EjecutarAsync(idCompania, "ResumenIncentivos", It.IsAny<ContextoReporteIncentivosDto>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Consultar_CuandoCasoDeUsoLanzaInvalidOperationException_DeberiaRetornarBadRequest()
    {
        var mockCasoDeUso = new Mock<IConsultarReporteIncentivosCasoDeUso>();
        mockCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<ContextoReporteIncentivosDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Código de incentivo inválido"));
        var controlador = CrearControlador(mockCasoDeUso.Object);
        var request = new ConsultarReporteIncentivosRequest
        {
            CompaniaId = Guid.NewGuid().ToString(),
            CodigoIncentivo = "X"
        };

        var resultado = await controlador.Consultar(request, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.Equal(400, badRequest.StatusCode);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task Consultar_CuandoCasoDeUsoLanzaUnauthorizedAccessException_DeberiaRetornarBadRequest()
    {
        var mockCasoDeUso = new Mock<IConsultarReporteIncentivosCasoDeUso>();
        mockCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<ContextoReporteIncentivosDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("No autorizado"));
        var controlador = CrearControlador(mockCasoDeUso.Object);
        var request = new ConsultarReporteIncentivosRequest
        {
            CompaniaId = Guid.NewGuid().ToString(),
            CodigoIncentivo = "ResumenIncentivos"
        };

        var resultado = await controlador.Consultar(request, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.Equal(400, badRequest.StatusCode);
    }
}
