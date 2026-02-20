using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Inmuebles.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarInmueblesCasoDeUso.
/// </summary>
public class ConsultarInmueblesCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IInmuebleRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarInmueblesCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias
    /// </summary>
    public ConsultarInmueblesCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IInmuebleRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarInmueblesCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarInmueblesCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarInmueblesCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarTodosLosInmuebles()
    {
        var idVenta = Guid.NewGuid();
        var request = new ConsultarInmueblesRequest(IdVentas: idVenta);

        var inmueble = new Inmueble
        {
            IdInmuebles = Guid.NewGuid(),
            IdVentas = idVenta,
            IdCatTipoBien = "CASA",
            IdCatProvincia = "PICHINCHA",
            IdCatCiudad = "QUITO",
            CallePrincipal = "Av. Amazonas",
            NumeroCasa = "N45-123"
        };
        inmueble.MarcarCreacion("test");

        _mockRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarInmueblesFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Inmueble> { inmueble });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.True(resultado.Datos.Count > 0);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarInmueblesPaginados()
    {
        var idVenta = Guid.NewGuid();
        var request = new ConsultarInmueblesRequest(IdVentas: idVenta);

        var inmueble = new Inmueble
        {
            IdInmuebles = Guid.NewGuid(),
            IdVentas = idVenta,
            IdCatTipoBien = "CASA",
            IdCatProvincia = "PICHINCHA",
            IdCatCiudad = "QUITO",
            CallePrincipal = "Av. Amazonas",
            NumeroCasa = "N45-123"
        };
        inmueble.MarcarCreacion("test");

        _mockRepositorio
            .Setup(r => r.ConsultarAsync(It.IsAny<ConsultarInmueblesFiltros>(), 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Inmueble> { inmueble }, 1));

        var resultado = await _casoDeUso.EjecutarAsync(request, pagina: 1, tamanoPagina: 10);

        Assert.NotNull(resultado);
        Assert.True(resultado.Datos.Count > 0);
    }

    [Fact]
    public async Task EjecutarAsync_SinResultados_DeberiaRetornarListaVacia()
    {
        var request = new ConsultarInmueblesRequest(IdVentas: Guid.NewGuid());

        _mockRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarInmueblesFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Inmueble>());

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(0, resultado.Datos.Count);
    }
}
