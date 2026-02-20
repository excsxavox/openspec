using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para EliminarMetodoPagoCasoDeUso.
/// </summary>
public class EliminarMetodoPagoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IMetodoPagoRepositorio> _mockRepositorio;
    private readonly Mock<ILogger<EliminarMetodoPagoCasoDeUso>> _mockLogger;
    private readonly EliminarMetodoPagoCasoDeUso _casoDeUso;

    public EliminarMetodoPagoCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IMetodoPagoRepositorio>();
        _mockLogger = new Mock<ILogger<EliminarMetodoPagoCasoDeUso>>();
        _casoDeUso = new EliminarMetodoPagoCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EliminarMetodoPagoCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EliminarMetodoPagoCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarResultadoExitoso()
    {
        var idMetodoPago = Guid.NewGuid();
        var metodoPago = new MetodoPago
        {
            IdMetodosPago = idMetodoPago
        };
        metodoPago.MarcarCreacion("test");

        var request = new EliminarMetodoPagoRequest { IdMetodosPago = idMetodoPago };

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idMetodoPago, It.IsAny<CancellationToken>()))
            .ReturnsAsync(metodoPago);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdConTrackingAsync(idMetodoPago, It.IsAny<CancellationToken>()))
            .ReturnsAsync(metodoPago);

        _mockRepositorio
            .Setup(r => r.ActualizarAsync(It.IsAny<MetodoPago>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(metodoPago);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsExitoso);
        Assert.Equal(idMetodoPago, resultado.Valor!.IdMetodosPago);
    }

    [Fact]
    public async Task EjecutarAsync_ConMetodoPagoInexistente_DeberiaRetornarFallo()
    {
        var idMetodoPago = Guid.NewGuid();
        var request = new EliminarMetodoPagoRequest { IdMetodosPago = idMetodoPago };

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idMetodoPago, It.IsAny<CancellationToken>()))
            .ReturnsAsync((MetodoPago?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConMetodoPagoYaInactivo_DeberiaRetornarFallo()
    {
        var idMetodoPago = Guid.NewGuid();
        var metodoPagoInactivo = new MetodoPago
        {
            IdMetodosPago = idMetodoPago
        };
        metodoPagoInactivo.MarcarCreacion("test");
        metodoPagoInactivo.MarcarEliminacion("test");

        var request = new EliminarMetodoPagoRequest { IdMetodosPago = idMetodoPago };

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idMetodoPago, It.IsAny<CancellationToken>()))
            .ReturnsAsync(metodoPagoInactivo);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("ya está inactivo", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarFallo()
    {
        var idMetodoPago = Guid.NewGuid();
        var request = new EliminarMetodoPagoRequest { IdMetodosPago = idMetodoPago };

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idMetodoPago, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error de BD"));

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al eliminar método de pago", resultado.Error);
    }
}
