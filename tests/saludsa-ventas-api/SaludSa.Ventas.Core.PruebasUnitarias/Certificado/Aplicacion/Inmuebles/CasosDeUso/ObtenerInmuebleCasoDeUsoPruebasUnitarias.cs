using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Inmuebles.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ObtenerInmuebleCasoDeUso.
/// </summary>
public class ObtenerInmuebleCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IInmuebleRepositorio> _mockRepositorio;
    private readonly Mock<ILogger<ObtenerInmuebleCasoDeUso>> _mockLogger;
    private readonly ObtenerInmuebleCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias
    /// </summary>
    public ObtenerInmuebleCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IInmuebleRepositorio>();
        _mockLogger = new Mock<ILogger<ObtenerInmuebleCasoDeUso>>();
        _casoDeUso = new ObtenerInmuebleCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerInmuebleCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerInmuebleCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConInmuebleExistente_DeberiaRetornarInmueble()
    {
        var idInmueble = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var request = new ObtenerInmuebleRequest(IdInmuebles: idInmueble);

        var inmueble = new Inmueble
        {
            IdInmuebles = idInmueble,
            IdVentas = idVenta,
            IdCatTipoBien = "CASA",
            IdCatProvincia = "PICHINCHA",
            IdCatCiudad = "QUITO",
            CallePrincipal = "Av. Amazonas",
            NumeroCasa = "N45-123"
        };
        inmueble.MarcarCreacion("test");

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInmueble, It.IsAny<CancellationToken>()))
            .ReturnsAsync(inmueble);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(idInmueble, resultado.Valor!.Inmueble.IdInmuebles);
    }

    [Fact]
    public async Task EjecutarAsync_ConInmuebleInexistente_DeberiaRetornarFallo()
    {
        var idInmueble = Guid.NewGuid();
        var request = new ObtenerInmuebleRequest(IdInmuebles: idInmueble);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInmueble, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Inmueble?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró el inmueble", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionGeneral_DeberiaRetornarFallo()
    {
        var idInmueble = Guid.NewGuid();
        var request = new ObtenerInmuebleRequest(IdInmuebles: idInmueble);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInmueble, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al obtener inmueble", resultado.Error);
    }
}
