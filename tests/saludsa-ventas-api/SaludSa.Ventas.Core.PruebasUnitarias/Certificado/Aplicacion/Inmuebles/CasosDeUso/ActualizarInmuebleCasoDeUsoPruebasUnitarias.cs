using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Inmuebles.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ActualizarInmuebleCasoDeUso.
/// </summary>
public class ActualizarInmuebleCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IInmuebleRepositorio> _mockRepositorio;
    private readonly Mock<ILogger<ActualizarInmuebleCasoDeUso>> _mockLogger;
    private readonly ActualizarInmuebleCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias
    /// </summary>
    public ActualizarInmuebleCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IInmuebleRepositorio>();
        _mockLogger = new Mock<ILogger<ActualizarInmuebleCasoDeUso>>();
        _casoDeUso = new ActualizarInmuebleCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarInmuebleCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarInmuebleCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarInmuebleActualizado()
    {
        var idInmueble = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var request = new ActualizarInmuebleRequest(
            IdInmuebles: idInmueble,
            IdVentas: idVenta,
            IdCatTipoBien: "CASA",
            IdCatProvincia: "PICHINCHA",
            IdCatCiudad: "QUITO",
            CallePrincipal: "Av. Amazonas",
            NumeroCasa: "N45-123");

        var inmuebleExistente = new Inmueble
        {
            IdInmuebles = idInmueble,
            IdVentas = idVenta,
            CallePrincipal = "Av. Amazonas",
            NumeroCasa = "N45-123"
        };
        inmuebleExistente.MarcarCreacion("test");

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInmueble, It.IsAny<CancellationToken>()))
            .ReturnsAsync(inmuebleExistente);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdConTrackingAsync(idInmueble, It.IsAny<CancellationToken>()))
            .ReturnsAsync(inmuebleExistente);

        _mockRepositorio
            .Setup(r => r.ActualizarAsync(It.IsAny<Inmueble>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Inmueble i, CancellationToken _) => i);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(idInmueble, resultado.Valor!.IdInmuebles);
    }

    [Fact]
    public async Task EjecutarAsync_ConCallePrincipalVacia_DeberiaRetornarFallo()
    {
        var request = new ActualizarInmuebleRequest(
            IdInmuebles: Guid.NewGuid(),
            IdVentas: Guid.NewGuid(),
            IdCatTipoBien: "CASA",
            IdCatProvincia: "PICHINCHA",
            IdCatCiudad: "QUITO",
            CallePrincipal: "",
            NumeroCasa: "N45-123");

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("calle principal", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConNumeroCasaVacio_DeberiaRetornarFallo()
    {
        var request = new ActualizarInmuebleRequest(
            IdInmuebles: Guid.NewGuid(),
            IdVentas: Guid.NewGuid(),
            IdCatTipoBien: "CASA",
            IdCatProvincia: "PICHINCHA",
            IdCatCiudad: "QUITO",
            CallePrincipal: "Av. Amazonas",
            NumeroCasa: "");

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("número de casa", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConInmuebleInexistente_DeberiaRetornarFallo()
    {
        var idInmueble = Guid.NewGuid();
        var request = new ActualizarInmuebleRequest(
            IdInmuebles: idInmueble,
            IdVentas: Guid.NewGuid(),
            IdCatTipoBien: "CASA",
            IdCatProvincia: "PICHINCHA",
            IdCatCiudad: "QUITO",
            CallePrincipal: "Av. Amazonas",
            NumeroCasa: "N45-123");

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInmueble, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Inmueble?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró el inmueble", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionGeneral_DeberiaRetornarFallo()
    {
        var idInmueble = Guid.NewGuid();
        var request = new ActualizarInmuebleRequest(
            IdInmuebles: idInmueble,
            IdVentas: Guid.NewGuid(),
            IdCatTipoBien: "CASA",
            IdCatProvincia: "PICHINCHA",
            IdCatCiudad: "QUITO",
            CallePrincipal: "Av. Amazonas",
            NumeroCasa: "N45-123");

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInmueble, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al actualizar inmueble", resultado.Error);
    }
}
