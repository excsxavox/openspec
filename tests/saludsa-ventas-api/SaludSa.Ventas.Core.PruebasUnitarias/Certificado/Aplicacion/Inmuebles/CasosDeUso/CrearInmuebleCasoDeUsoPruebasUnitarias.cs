using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Inmuebles.CasosDeUso;

/// <summary>
/// Pruebas unitarias para CrearInmuebleCasoDeUso.
/// </summary>
public class CrearInmuebleCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IInmuebleRepositorio> _mockRepositorio;
    private readonly Mock<IVentaRepositorio> _mockVentaRepositorio;
    private readonly Mock<ILogger<CrearInmuebleCasoDeUso>> _mockLogger;
    private readonly CrearInmuebleCasoDeUso _casoDeUso;

    public CrearInmuebleCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IInmuebleRepositorio>();
        _mockVentaRepositorio = new Mock<IVentaRepositorio>();
        _mockLogger = new Mock<ILogger<CrearInmuebleCasoDeUso>>();
        _casoDeUso = new CrearInmuebleCasoDeUso(
            _mockRepositorio.Object,
            _mockVentaRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearInmuebleCasoDeUso(null!, _mockVentaRepositorio.Object, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConVentaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearInmuebleCasoDeUso(_mockRepositorio.Object, null!, _mockLogger.Object));
        Assert.Equal("ventaRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearInmuebleCasoDeUso(_mockRepositorio.Object, _mockVentaRepositorio.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarInmuebleCreado()
    {
        var idVenta = Guid.NewGuid();
        var request = new CrearInmuebleRequest(
            IdVentas: idVenta,
            IdCatTipoBien: "INMUEBLE",
            IdCatProvincia: "PICHINCHA",
            IdCatCiudad: "QUITO",
            CallePrincipal: "Av. 10 de Agosto",
            NumeroCasa: "123");

        var ventaActiva = new Venta { IdVentas = idVenta };
        ventaActiva.MarcarCreacion("test");

        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventaActiva);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Inmueble?)null);

        _mockRepositorio
            .Setup(r => r.CrearAsync(It.IsAny<Inmueble>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Inmueble i, CancellationToken _) => i);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsExitoso);
        Assert.Equal(idVenta, resultado.Valor!.IdVentas);
    }

    [Fact]
    public async Task EjecutarAsync_ConCallePrincipalVacia_DeberiaRetornarFallo()
    {
        var request = new CrearInmuebleRequest(
            IdVentas: Guid.NewGuid(),
            IdCatTipoBien: "INMUEBLE",
            IdCatProvincia: "PICHINCHA",
            IdCatCiudad: "QUITO",
            CallePrincipal: "",
            NumeroCasa: "123");

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("calle principal", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConNumeroCasaVacio_DeberiaRetornarFallo()
    {
        var request = new CrearInmuebleRequest(
            IdVentas: Guid.NewGuid(),
            IdCatTipoBien: "INMUEBLE",
            IdCatProvincia: "PICHINCHA",
            IdCatCiudad: "QUITO",
            CallePrincipal: "Av. Principal",
            NumeroCasa: "");

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("número de casa", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConVentaInexistente_DeberiaRetornarFallo()
    {
        var idVenta = Guid.NewGuid();
        var request = new CrearInmuebleRequest(
            IdVentas: idVenta,
            IdCatTipoBien: "INMUEBLE",
            IdCatProvincia: "PICHINCHA",
            IdCatCiudad: "QUITO",
            CallePrincipal: "Av. Principal",
            NumeroCasa: "123");

        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Venta?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró la venta", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConInmuebleActivoExistente_DeberiaRetornarFallo()
    {
        var idVenta = Guid.NewGuid();
        var request = new CrearInmuebleRequest(
            IdVentas: idVenta,
            IdCatTipoBien: "INMUEBLE",
            IdCatProvincia: "PICHINCHA",
            IdCatCiudad: "QUITO",
            CallePrincipal: "Av. Principal",
            NumeroCasa: "123");

        var ventaActiva = new Venta { IdVentas = idVenta };
        ventaActiva.MarcarCreacion("test");

        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventaActiva);

        var inmuebleExistente = new Inmueble { IdInmuebles = Guid.NewGuid() };
        inmuebleExistente.MarcarCreacion("test");

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(inmuebleExistente);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("Ya existe un inmueble activo", resultado.Error);
    }
}
