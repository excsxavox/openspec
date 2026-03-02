using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarActividadRecienteCasoDeUso.
/// </summary>
public class ConsultarActividadRecienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentaRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarActividadRecienteCasoDeUso _casoDeUso;

    public ConsultarActividadRecienteCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IVentaRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarActividadRecienteCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarActividadRecienteCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarActividadRecienteCasoDeUso(_mockRepositorio.Object, null!));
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
            IdCliente = Guid.NewGuid(),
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
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaRelanzarExcepcion()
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

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(request));
        Assert.Equal("Error de prueba", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConVenta_DeberiaMapearActividadRecienteCorrectamente()
    {
        var request = new ConsultarActividadRecienteRequest
        {
            IdCliente = Guid.NewGuid(),
            Limite = 5
        };

        var idVenta = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var ventaEstado = new Venta
        {
            IdVentas = idVenta,
            IdCompania = idCompania,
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
        Assert.Equal(idVenta, resultado.Actividades[0].IdVenta);
        Assert.Equal("COMPLETADO", resultado.Actividades[0].IdCatEstado);
        Assert.Equal("MENSUAL", resultado.Actividades[0].IdCatPeriodicidadPago);
        Assert.Equal(1, resultado.Actividades[0].IdPlan);
        Assert.Equal(idCompania, resultado.Actividades[0].IdCompania);
    }
}
