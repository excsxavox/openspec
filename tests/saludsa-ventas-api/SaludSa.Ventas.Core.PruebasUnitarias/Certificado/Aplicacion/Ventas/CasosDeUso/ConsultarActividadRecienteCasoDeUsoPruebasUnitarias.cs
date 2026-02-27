using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Dtos.ConsultarActividadReciente;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarActividadRecienteCasoDeUso.
/// </summary>
public class ConsultarActividadRecienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentaRepositorio> _mockRepositorio;
    private readonly Mock<IDependenciasServiciosCustomerSupportFichaCliente> _mockServiciosCustomerSupport;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarActividadRecienteCasoDeUso _casoDeUso;

    public ConsultarActividadRecienteCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IVentaRepositorio>();
        _mockServiciosCustomerSupport = new Mock<IDependenciasServiciosCustomerSupportFichaCliente>();
        ConfigurarMocksCustomerSupportVacios(_mockServiciosCustomerSupport);
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarActividadRecienteCasoDeUso(
            _mockRepositorio.Object,
            _mockServiciosCustomerSupport.Object,
            _mockLogger.Object);
    }

    private static void ConfigurarMocksCustomerSupportVacios(Mock<IDependenciasServiciosCustomerSupportFichaCliente> mock)
    {
        var mockIncidentes = new Mock<IServicioIncidentesCustomerSupport>();
        mockIncidentes.Setup(s => s.ObtenerIncidentesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<IncidenteExternoDto>());
        var mockControlCalidad = new Mock<IServicioControlCalidadCustomerSupport>();
        mockControlCalidad.Setup(s => s.ObtenerControlCalidadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<ControlCalidadExternoDto>());
        var mockCitas = new Mock<IServicioCitasCustomerSupport>();
        mockCitas.Setup(s => s.ObtenerCitasAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<CitaExternoDto>());
        var mockCustomerService = new Mock<IServicioCustomerServiceCustomerSupport>();
        mockCustomerService.Setup(s => s.ObtenerCustomerServiceAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<CustomerServiceExternoDto>());
        var mockWelcomeCampaign = new Mock<IServicioWelcomeCampaignCustomerSupport>();
        mockWelcomeCampaign.Setup(s => s.ObtenerWelcomeCampaignAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<WelcomeCampaignExternoDto>());
        mock.Setup(x => x.Incidentes).Returns(mockIncidentes.Object);
        mock.Setup(x => x.ControlCalidad).Returns(mockControlCalidad.Object);
        mock.Setup(x => x.Citas).Returns(mockCitas.Object);
        mock.Setup(x => x.CustomerService).Returns(mockCustomerService.Object);
        mock.Setup(x => x.WelcomeCampaign).Returns(mockWelcomeCampaign.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarActividadRecienteCasoDeUso(null!, _mockServiciosCustomerSupport.Object, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServiciosCustomerSupportNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarActividadRecienteCasoDeUso(_mockRepositorio.Object, null!, _mockLogger.Object));
        Assert.Equal("serviciosCustomerSupport", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarActividadRecienteCasoDeUso(_mockRepositorio.Object, _mockServiciosCustomerSupport.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConVentasExistentes_DeberiaRetornarActividades()
    {
        var idCliente = Guid.NewGuid();
        var request = new ConsultarActividadRecienteRequest
        {
            IdCliente = idCliente,
            Limite = 5
        };

        var venta = new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdCompania = Guid.NewGuid(),
            IdClienteTipoTitular = idCliente,
            IdVendedor = Guid.NewGuid(),
            IdProducto = 1,
            IdGrupoProducto = 1,
            IdPlan = 1,
            IdCatEstado = "COMPLETADO",
            IdCatPeriodicidadPago = "MENSUAL",
            Monto = 100m,
            FechaVenta = DateTime.UtcNow
        };
        venta.MarcarCreacion("test");
        var ventas = new List<Venta> { venta };

        _mockRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarVentasFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventas);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Single(resultado.Actividades);
    }

    [Fact]
    public async Task EjecutarAsync_SinVentas_DeberiaRetornarListaVacia()
    {
        var request = new ConsultarActividadRecienteRequest
        {
            IdCliente = Guid.NewGuid(),
            Limite = 5
        };

        _mockRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarVentasFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta>());

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Actividades);
    }

    [Fact]
    public async Task EjecutarAsync_ConLimite_DeberiaRespetarLimite()
    {
        var request = new ConsultarActividadRecienteRequest
        {
            IdVendedor = Guid.NewGuid(),
            Limite = 2
        };

        var ventas = Enumerable.Range(0, 5).Select(i =>
        {
            var v = new Venta
            {
                IdVentas = Guid.NewGuid(),
                IdCompania = Guid.NewGuid(),
                IdClienteTipoTitular = Guid.NewGuid(),
                IdVendedor = Guid.NewGuid(),
                IdProducto = 1,
                IdGrupoProducto = 1,
                IdPlan = 1,
                IdCatEstado = "PENDIENTE",
                IdCatPeriodicidadPago = "ANUAL",
                Monto = 100m,
                FechaVenta = DateTime.UtcNow
            };
            v.MarcarCreacion("test");
            return v;
        }).ToList();

        _mockRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarVentasFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventas);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(2, resultado.Actividades.Count);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaRegistrarErrorYRelanzar()
    {
        var request = new ConsultarActividadRecienteRequest
        {
            IdCliente = Guid.NewGuid(),
            Limite = 10
        };

        _mockRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarVentasFiltros>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(request));

        _mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConEstadoCompletado_DeberiaMapearEstadoCorrectamente()
    {
        var request = new ConsultarActividadRecienteRequest
        {
            IdCliente = Guid.NewGuid(),
            Limite = 5
        };

        var ventaEstado = new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdCompania = Guid.NewGuid(),
            IdClienteTipoTitular = Guid.NewGuid(),
            IdVendedor = Guid.NewGuid(),
            IdProducto = 1,
            IdGrupoProducto = 1,
            IdPlan = 1,
            IdCatEstado = "COMPLETADO",
            IdCatPeriodicidadPago = "MENSUAL",
            Monto = 100m,
            FechaVenta = DateTime.UtcNow
        };
        ventaEstado.MarcarCreacion("test");
        var ventas = new List<Venta> { ventaEstado };

        _mockRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarVentasFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventas);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Single(resultado.Actividades);
        Assert.Equal("Completado", resultado.Actividades[0].Estado);
        Assert.Contains("Pago mensual", resultado.Actividades[0].Titulo);
    }
}
