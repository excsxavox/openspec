using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.FichaClienteCallCenter.v1;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;
using Xunit;

namespace SaludSa.Ventas.Api.PruebasUnitarias.PuntosFinales.FichaClienteCallCenter.v1;

/// <summary>
/// Pruebas unitarias para <see cref="FichaClienteCallCenterControlador"/>.
/// </summary>
public class FichaClienteCallCenterControladorPruebasUnitarias
{
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IObtenerFichaClienteCallCenterCasoDeUso> _mockCasoDeUso;
    private readonly FichaClienteCallCenterControlador _controlador;

    public FichaClienteCallCenterControladorPruebasUnitarias()
    {
        _mockLogger = new Mock<ILoggerPort>();
        _mockCasoDeUso = new Mock<IObtenerFichaClienteCallCenterCasoDeUso>();
        _controlador = new FichaClienteCallCenterControlador(
            _mockLogger.Object,
            _mockCasoDeUso.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
    }

    #region Constructor

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new FichaClienteCallCenterControlador(
                null!,
                _mockCasoDeUso.Object));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new FichaClienteCallCenterControlador(
                _mockLogger.Object,
                null!));
        Assert.Equal("obtenerFichaClienteCallCenterCasoDeUso", ex.ParamName);
    }

    #endregion

    #region ObtenerFichaClienteCallCenter

    [Fact]
    public async Task ObtenerFichaClienteCallCenter_ConNumeroIdentificacionVacio_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerFichaClienteCallCenter(
            numeroIdentificacion: null,
            esSponsor: false,
            idSponsor: null,
            cancellationToken: CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockCasoDeUso.Verify(
            x => x.EjecutarAsync(It.IsAny<FichaClienteCallCenterRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerFichaClienteCallCenter_Exitoso_DeberiaRetornarOk()
    {
        const string cedula = "1802956159";
        var respuesta = new FichaClienteCallCenterRespuestaPorCedula(
            new List<FichaClienteCallCenterRespuesta> { new FichaClienteCallCenterRespuesta(new List<FichaClienteCallCenterItem>()) });
        _mockCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<FichaClienteCallCenterRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerFichaClienteCallCenter(
            cedula,
            esSponsor: false,
            idSponsor: null,
            cancellationToken: CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockCasoDeUso.Verify(
            x => x.EjecutarAsync(
                It.Is<FichaClienteCallCenterRequest>(r => r.NumeroIdentificacion == cedula),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerFichaClienteCallCenter_ConExcepcion_DeberiaRetornarError500()
    {
        _mockCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<FichaClienteCallCenterRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _controlador.ObtenerFichaClienteCallCenter(
            "1802956159",
            esSponsor: false,
            idSponsor: null,
            cancellationToken: CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
    }

    #endregion
}
