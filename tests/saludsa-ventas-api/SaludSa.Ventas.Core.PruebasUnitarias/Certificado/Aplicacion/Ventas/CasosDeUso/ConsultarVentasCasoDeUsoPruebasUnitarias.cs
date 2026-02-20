using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarVentasCasoDeUso.
/// </summary>
public class ConsultarVentasCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentaRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarVentasCasoDeUso _casoDeUso;

    public ConsultarVentasCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IVentaRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarVentasCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarVentasCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarVentasCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var idCompania = Guid.NewGuid();
        var request = new ConsultarVentasRequest(IdCompania: idCompania);
        var ventas = new List<Venta>
        {
            new Venta
            {
                IdVentas = Guid.NewGuid(),
                IdCompania = idCompania,
                IdClienteTipoTitular = Guid.NewGuid(),
                IdVendedor = Guid.NewGuid(),
                IdProducto = 1,
                IdGrupoProducto = 1,
                IdPlan = 1,
                IdCatEstado = "PENDIENTE",
                Monto = 100m,
                FechaVenta = DateTime.UtcNow
            }
        };

        _mockRepositorio
            .Setup(r => r.ConsultarAsync(
                It.IsAny<ConsultarVentasFiltros>(),
                1, 10,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ventas, 1));

        var resultado = await _casoDeUso.EjecutarAsync(request, idCompania, 1, 10);

        Assert.NotNull(resultado);
        Assert.True(resultado.EsPaginada);
        Assert.Single(resultado.Datos);
        Assert.Equal(1, resultado.TotalRegistros);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarRespuestaSinPaginacion()
    {
        var idCompania = Guid.NewGuid();
        var request = new ConsultarVentasRequest(IdCompania: idCompania);

        _mockRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarVentasFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta>());

        var resultado = await _casoDeUso.EjecutarAsync(request, idCompania, null, null);

        Assert.NotNull(resultado);
        Assert.False(resultado.EsPaginada);
        Assert.Empty(resultado.Datos);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacionYVentasVacias_DeberiaRetornarListaVacia()
    {
        var idCompania = Guid.NewGuid();
        var request = new ConsultarVentasRequest(IdCompania: idCompania);

        _mockRepositorio
            .Setup(r => r.ConsultarAsync(
                It.IsAny<ConsultarVentasFiltros>(),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Venta>(), 0));

        var resultado = await _casoDeUso.EjecutarAsync(request, idCompania, 1, 10);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Datos);
        Assert.Equal(0, resultado.TotalRegistros);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaRegistrarErrorYRelanzar()
    {
        var idCompania = Guid.NewGuid();
        var request = new ConsultarVentasRequest(IdCompania: idCompania);

        _mockRepositorio
            .Setup(r => r.ConsultarAsync(
                It.IsAny<ConsultarVentasFiltros>(),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(request, idCompania, 1, 10));

        _mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
