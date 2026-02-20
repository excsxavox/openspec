using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ActualizarMetodoPagoCasoDeUso.
/// </summary>
public class ActualizarMetodoPagoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IMetodoPagoRepositorio> _mockRepositorio;
    private readonly Mock<ILogger<ActualizarMetodoPagoCasoDeUso>> _mockLogger;
    private readonly ActualizarMetodoPagoCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias
    /// </summary>
    public ActualizarMetodoPagoCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IMetodoPagoRepositorio>();
        _mockLogger = new Mock<ILogger<ActualizarMetodoPagoCasoDeUso>>();
        _casoDeUso = new ActualizarMetodoPagoCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarMetodoPagoCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarMetodoPagoCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarMetodoPagoActualizado()
    {
        var idMetodoPago = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var request = new ActualizarMetodoPagoRequest
        {
            IdMetodosPago = idMetodoPago,
            IdVentas = idVenta,
            IdCatTipoMetodoPago = "TARJETA_CREDITO",
            Observaciones = "Actualizado"
        };

        var metodoPagoExistente = new MetodoPago
        {
            IdMetodosPago = idMetodoPago,
            IdVentas = idVenta,
            IdCatTipoMetodoPago = "TARJETA_CREDITO"
        };
        metodoPagoExistente.MarcarCreacion("test");

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idMetodoPago, It.IsAny<CancellationToken>()))
            .ReturnsAsync(metodoPagoExistente);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdConTrackingAsync(idMetodoPago, It.IsAny<CancellationToken>()))
            .ReturnsAsync(metodoPagoExistente);

        _mockRepositorio
            .Setup(r => r.ActualizarAsync(It.IsAny<MetodoPago>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MetodoPago mp, CancellationToken _) => mp);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(idMetodoPago, resultado.Valor!.IdMetodosPago);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdVentasVacio_DeberiaRetornarFallo()
    {
        var request = new ActualizarMetodoPagoRequest
        {
            IdMetodosPago = Guid.NewGuid(),
            IdVentas = Guid.Empty,
            IdCatTipoMetodoPago = "TARJETA_CREDITO"
        };

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("ID de venta", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConTipoMetodoPagoVacio_DeberiaRetornarFallo()
    {
        var request = new ActualizarMetodoPagoRequest
        {
            IdMetodosPago = Guid.NewGuid(),
            IdVentas = Guid.NewGuid(),
            IdCatTipoMetodoPago = ""
        };

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("tipo de método de pago", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConMetodoPagoInexistente_DeberiaRetornarFallo()
    {
        var idMetodoPago = Guid.NewGuid();
        var request = new ActualizarMetodoPagoRequest
        {
            IdMetodosPago = idMetodoPago,
            IdVentas = Guid.NewGuid(),
            IdCatTipoMetodoPago = "TARJETA_CREDITO"
        };

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idMetodoPago, It.IsAny<CancellationToken>()))
            .ReturnsAsync((MetodoPago?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró el método de pago", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConMetodoPagoInactivo_DeberiaRetornarFallo()
    {
        var idMetodoPago = Guid.NewGuid();
        var request = new ActualizarMetodoPagoRequest
        {
            IdMetodosPago = idMetodoPago,
            IdVentas = Guid.NewGuid(),
            IdCatTipoMetodoPago = "TARJETA_CREDITO"
        };

        var metodoPagoInactivo = new MetodoPago
        {
            IdMetodosPago = idMetodoPago,
            IdVentas = Guid.NewGuid(),
            IdCatTipoMetodoPago = "TARJETA_CREDITO"
        };
        metodoPagoInactivo.MarcarCreacion("test");
        metodoPagoInactivo.MarcarEliminacion("test");

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idMetodoPago, It.IsAny<CancellationToken>()))
            .ReturnsAsync(metodoPagoInactivo);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("inactivo", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionGeneral_DeberiaRetornarFallo()
    {
        var idMetodoPago = Guid.NewGuid();
        var request = new ActualizarMetodoPagoRequest
        {
            IdMetodosPago = idMetodoPago,
            IdVentas = Guid.NewGuid(),
            IdCatTipoMetodoPago = "TARJETA_CREDITO"
        };

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idMetodoPago, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al actualizar método de pago", resultado.Error);
    }
}
