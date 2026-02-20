using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para EliminarVentaCasoDeUso.
/// </summary>
public class EliminarVentaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentaRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly EliminarVentaCasoDeUso _casoDeUso;

    public EliminarVentaCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IVentaRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new EliminarVentaCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EliminarVentaCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EliminarVentaCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarResultadoExitoso()
    {
        var idVenta = Guid.NewGuid();
        var ventaExistente = new Venta
        {
            IdVentas = idVenta
        };
        ventaExistente.MarcarCreacion("test");

        var request = new EliminarVentaRequest(IdVentas: idVenta);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventaExistente);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdConTrackingAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventaExistente);

        _mockRepositorio
            .Setup(r => r.ActualizarAsync(It.IsAny<Venta>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventaExistente);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsExitoso);
        Assert.Equal(idVenta, resultado.Valor!.IdVentas);
    }

    [Fact]
    public async Task EjecutarAsync_ConVentaInexistente_DeberiaRetornarFallo()
    {
        var idVenta = Guid.NewGuid();
        var request = new EliminarVentaRequest(IdVentas: idVenta);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Venta?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConVentaYaInactiva_DeberiaRetornarFallo()
    {
        var idVenta = Guid.NewGuid();
        var ventaInactiva = new Venta
        {
            IdVentas = idVenta
        };
        ventaInactiva.MarcarCreacion("test");
        ventaInactiva.MarcarEliminacion("test");

        var request = new EliminarVentaRequest(IdVentas: idVenta);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventaInactiva);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("ya está inactiva", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarFalloConMensaje()
    {
        var idVenta = Guid.NewGuid();
        var request = new EliminarVentaRequest(IdVentas: idVenta);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error de BD"));

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al eliminar venta", resultado.Error);
    }
}
