using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para CrearVentaCasoDeUso.
/// </summary>
public class CrearVentaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentaRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly CrearVentaCasoDeUso _casoDeUso;

    public CrearVentaCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IVentaRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new CrearVentaCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearVentaCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearVentaCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarResultadoExitoso()
    {
        var idCompania = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var request = new CrearVentaRequest(
            IdVentasPadre: null,
            IdClienteTipoContratante: Guid.NewGuid(),
            IdClienteTipoTitular: Guid.NewGuid(),
            IdIntervinienteTipoFacturacion: Guid.NewGuid(),
            IdGrupoProducto: 1,
            IdProducto: 1,
            IdPlan: 1,
            IdCatPeriodicidadPago: "MENSUAL",
            Monto: 500m,
            IdMetodosPago: null,
            IdCatEtapa: "PREVENTA",
            IdCatTipoVenta: "NUEVA",
            IdVendedor: Guid.NewGuid(),
            IdJerarquiaZona: Guid.NewGuid(),
            IdLugar: Guid.NewGuid());

        _mockRepositorio
            .Setup(r => r.CrearAsync(It.IsAny<Venta>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Venta v, CancellationToken _) =>
            {
                v.IdVentas = idVenta;
                return v;
            });

        var resultado = await _casoDeUso.EjecutarAsync(request, idCompania, "usuario-test");

        Assert.True(resultado.EsExitoso);
        Assert.Equal(idVenta, resultado.Valor!.IdVentas);
        Assert.Equal(idCompania, resultado.Valor.IdCompania);
    }

    [Fact]
    public async Task EjecutarAsync_ConMontoMenorOIgualACero_DeberiaRetornarFallo()
    {
        var request = new CrearVentaRequest(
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
            IdCatTipoVenta: "NUEVA",
            IdVendedor: Guid.NewGuid(),
            IdJerarquiaZona: Guid.NewGuid(),
            IdLugar: Guid.NewGuid());

        var resultado = await _casoDeUso.EjecutarAsync(request, Guid.NewGuid(), "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("monto", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConClienteContratanteVacio_DeberiaRetornarFallo()
    {
        var request = new CrearVentaRequest(
            IdVentasPadre: null,
            IdClienteTipoContratante: Guid.Empty,
            IdClienteTipoTitular: Guid.NewGuid(),
            IdIntervinienteTipoFacturacion: Guid.NewGuid(),
            IdGrupoProducto: 1,
            IdProducto: 1,
            IdPlan: 1,
            IdCatPeriodicidadPago: "MENSUAL",
            Monto: 100m,
            IdMetodosPago: null,
            IdCatEtapa: "PREVENTA",
            IdCatTipoVenta: "NUEVA",
            IdVendedor: Guid.NewGuid(),
            IdJerarquiaZona: Guid.NewGuid(),
            IdLugar: Guid.NewGuid());

        var resultado = await _casoDeUso.EjecutarAsync(request, Guid.NewGuid(), "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("IdClienteTipoContratante", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConClienteTitularVacio_DeberiaRetornarFallo()
    {
        var request = new CrearVentaRequest(
            IdVentasPadre: null,
            IdClienteTipoContratante: Guid.NewGuid(),
            IdClienteTipoTitular: Guid.Empty,
            IdIntervinienteTipoFacturacion: Guid.NewGuid(),
            IdGrupoProducto: 1,
            IdProducto: 1,
            IdPlan: 1,
            IdCatPeriodicidadPago: "MENSUAL",
            Monto: 100m,
            IdMetodosPago: null,
            IdCatEtapa: "PREVENTA",
            IdCatTipoVenta: "NUEVA",
            IdVendedor: Guid.NewGuid(),
            IdJerarquiaZona: Guid.NewGuid(),
            IdLugar: Guid.NewGuid());

        var resultado = await _casoDeUso.EjecutarAsync(request, Guid.NewGuid(), "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("IdClienteTipoTitular", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConVendedorVacio_DeberiaRetornarFallo()
    {
        var request = new CrearVentaRequest(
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
            IdCatTipoVenta: "NUEVA",
            IdVendedor: Guid.Empty,
            IdJerarquiaZona: Guid.NewGuid(),
            IdLugar: Guid.NewGuid());

        var resultado = await _casoDeUso.EjecutarAsync(request, Guid.NewGuid(), "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("IdVendedor", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_SinEstado_DeberiaUsarPendientePorDefecto()
    {
        var request = new CrearVentaRequest(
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
            IdCatTipoVenta: "NUEVA",
            IdVendedor: Guid.NewGuid(),
            IdJerarquiaZona: Guid.NewGuid(),
            IdLugar: Guid.NewGuid(),
            IdCatEstado: null);

        _mockRepositorio
            .Setup(r => r.CrearAsync(It.IsAny<Venta>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Venta v, CancellationToken _) =>
            {
                v.IdVentas = Guid.NewGuid();
                return v;
            });

        var resultado = await _casoDeUso.EjecutarAsync(request, Guid.NewGuid(), "usuario-test");

        Assert.True(resultado.EsExitoso);
        _mockRepositorio.Verify(
            r => r.CrearAsync(
                It.Is<Venta>(v => v.IdCatEstado == "PENDIENTE"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarFalloConMensaje()
    {
        var request = new CrearVentaRequest(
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
            IdCatTipoVenta: "NUEVA",
            IdVendedor: Guid.NewGuid(),
            IdJerarquiaZona: Guid.NewGuid(),
            IdLugar: Guid.NewGuid());

        _mockRepositorio
            .Setup(r => r.CrearAsync(It.IsAny<Venta>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error de BD"));

        var resultado = await _casoDeUso.EjecutarAsync(request, Guid.NewGuid(), "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al crear venta", resultado.Error);
    }
}
