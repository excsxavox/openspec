using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Cliente.v1;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Api.PruebasUnitarias.PuntosFinales.Cliente.v1;

/// <summary>
/// Pruebas unitarias para <see cref="ClienteControlador"/>.
/// </summary>
public class ClienteControladorPruebasUnitarias
{
    private static BuscarClientesCasoDeUso CrearBuscarClientesCasoDeUso() =>
        new BuscarClientesCasoDeUso(Mock.Of<IIntervinienteRepositorio>(), Mock.Of<ILoggerPort>());

    private static ClienteControlador CrearControlador(
        ILoggerPort logger,
        BuscarClientesCasoDeUso buscarClientesCasoDeUso,
        IBuscarClientePorContratanteTitularCasoDeUso buscarClientePorContratanteTitularCasoDeUso)
    {
        var controlador = new ClienteControlador(logger, buscarClientesCasoDeUso, buscarClientePorContratanteTitularCasoDeUso)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        return controlador;
    }

    #region Constructor

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var buscarCasoDeUso = CrearBuscarClientesCasoDeUso();
        var mockPorContratante = new Mock<IBuscarClientePorContratanteTitularCasoDeUso>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ClienteControlador(null!, buscarCasoDeUso, mockPorContratante.Object));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConBuscarClientesCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mockPorContratante = new Mock<IBuscarClientePorContratanteTitularCasoDeUso>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ClienteControlador(mockLogger.Object, null!, mockPorContratante.Object));

        Assert.Equal("buscarClientesCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConBuscarClientePorContratanteTitularNull_DeberiaLanzarArgumentNullException()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var buscarCasoDeUso = CrearBuscarClientesCasoDeUso();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ClienteControlador(mockLogger.Object, buscarCasoDeUso, null!));

        Assert.Equal("buscarClientePorContratanteTitularCasoDeUso", ex.ParamName);
    }

    #endregion

    #region BuscarClientePorContratanteTitular

    [Fact]
    public async Task BuscarClientePorContratanteTitular_ConBusquedaVacia_DeberiaRetornarBadRequest()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mockPorContratante = new Mock<IBuscarClientePorContratanteTitularCasoDeUso>();
        var controlador = CrearControlador(mockLogger.Object, CrearBuscarClientesCasoDeUso(), mockPorContratante.Object);

        var resultado = await controlador.BuscarClientePorContratanteTitular(busqueda: null);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        mockPorContratante.Verify(
            x => x.EjecutarAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task BuscarClientePorContratanteTitular_ConBusquedaValida_DeberiaRetornarOk()
    {
        var respuesta = RespuestaConsultaRepositorio<ClienteSimpleDto>.SinPaginacion(new List<ClienteSimpleDto>());
        var mockLogger = new Mock<ILoggerPort>();
        var mockPorContratante = new Mock<IBuscarClientePorContratanteTitularCasoDeUso>();
        mockPorContratante
            .Setup(x => x.EjecutarAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);
        var controlador = CrearControlador(mockLogger.Object, CrearBuscarClientesCasoDeUso(), mockPorContratante.Object);

        var resultado = await controlador.BuscarClientePorContratanteTitular(busqueda: "test");

        Assert.IsType<OkObjectResult>(resultado);
        mockPorContratante.Verify(
            x => x.EjecutarAsync(It.IsAny<Guid>(), "test", null, null, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task BuscarClientePorContratanteTitular_ConExcepcion_DeberiaRetornarError500()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mockPorContratante = new Mock<IBuscarClientePorContratanteTitularCasoDeUso>();
        mockPorContratante
            .Setup(x => x.EjecutarAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));
        var controlador = CrearControlador(mockLogger.Object, CrearBuscarClientesCasoDeUso(), mockPorContratante.Object);

        var resultado = await controlador.BuscarClientePorContratanteTitular(busqueda: "test");

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
    }

    #endregion
}
