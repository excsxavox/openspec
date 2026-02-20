using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ActualizarVentaCasoDeUso.
/// </summary>
public class ActualizarVentaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentaRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ActualizarVentaCasoDeUso _casoDeUso;

    public ActualizarVentaCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IVentaRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ActualizarVentaCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarVentaCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarVentaCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarResultadoExitoso()
    {
        var idVenta = Guid.NewGuid();
        var ventaExistente = new Venta
        {
            IdVentas = idVenta,
            IdCompania = Guid.NewGuid(),
            Monto = 100m
        };
        ventaExistente.MarcarCreacion("test");

        var request = new ActualizarVentaRequest(
            IdVentas: idVenta,
            IdVentasPadre: null,
            IdClienteTipoContratante: Guid.NewGuid(),
            IdClienteTipoTitular: Guid.NewGuid(),
            IdIntervinienteTipoFacturacion: Guid.NewGuid(),
            IdGrupoProducto: 1,
            IdProducto: 1,
            IdPlan: 1,
            IdCatPeriodicidadPago: "MENSUAL",
            Monto: 200m,
            IdMetodosPago: null,
            IdCatEtapa: "PREVENTA",
            IdCatEstado: "ACEPTADA",
            IdCatTipoVenta: "NUEVA",
            IdVendedor: Guid.NewGuid(),
            IdJerarquiaZona: Guid.NewGuid(),
            IdLugar: Guid.NewGuid());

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
    public async Task EjecutarAsync_ConMontoMenorOIgualACero_DeberiaRetornarFallo()
    {
        var request = new ActualizarVentaRequest(
            IdVentas: Guid.NewGuid(),
            IdVentasPadre: null,
            IdClienteTipoContratante: Guid.NewGuid(),
            IdClienteTipoTitular: Guid.NewGuid(),
            IdIntervinienteTipoFacturacion: Guid.NewGuid(),
            IdGrupoProducto: 1,
            IdProducto: 1,
            IdPlan: 1,
            IdCatPeriodicidadPago: "MENSUAL",
            Monto: 0m,
            IdMetodosPago: null,
            IdCatEtapa: "PREVENTA",
            IdCatEstado: "PENDIENTE",
            IdCatTipoVenta: "NUEVA",
            IdVendedor: Guid.NewGuid(),
            IdJerarquiaZona: Guid.NewGuid(),
            IdLugar: Guid.NewGuid());

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("monto", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConVentaInexistente_DeberiaRetornarFallo()
    {
        var idVenta = Guid.NewGuid();
        var request = new ActualizarVentaRequest(
            IdVentas: idVenta,
            IdVentasPadre: null,
            IdClienteTipoContratante: Guid.NewGuid(),
            IdClienteTipoTitular: Guid.NewGuid(),
            IdIntervinienteTipoFacturacion: Guid.NewGuid(),
            IdGrupoProducto: 1,
            IdProducto: 1,
            IdPlan: 1,
            IdCatPeriodicidadPago: "MENSUAL",
            Monto: 100m,
            IdMetodosPago: null,
            IdCatEtapa: "PREVENTA",
            IdCatEstado: "PENDIENTE",
            IdCatTipoVenta: "NUEVA",
            IdVendedor: Guid.NewGuid(),
            IdJerarquiaZona: Guid.NewGuid(),
            IdLugar: Guid.NewGuid());

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Venta?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarFalloConMensaje()
    {
        var idVenta = Guid.NewGuid();
        var request = new ActualizarVentaRequest(
            IdVentas: idVenta,
            IdVentasPadre: null,
            IdClienteTipoContratante: Guid.NewGuid(),
            IdClienteTipoTitular: Guid.NewGuid(),
            IdIntervinienteTipoFacturacion: Guid.NewGuid(),
            IdGrupoProducto: 1,
            IdProducto: 1,
            IdPlan: 1,
            IdCatPeriodicidadPago: "MENSUAL",
            Monto: 100m,
            IdMetodosPago: null,
            IdCatEtapa: "PREVENTA",
            IdCatEstado: "PENDIENTE",
            IdCatTipoVenta: "NUEVA",
            IdVendedor: Guid.NewGuid(),
            IdJerarquiaZona: Guid.NewGuid(),
            IdLugar: Guid.NewGuid());

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error de BD"));

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al actualizar venta", resultado.Error);
    }
}
