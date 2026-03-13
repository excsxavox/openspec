using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerResumenIncentivosOrquestadoCasoDeUso"/>.
/// </summary>
public class ObtenerResumenIncentivosOrquestadoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IParametrizacionIncentivoRepositorio> _mockParametrizacion;
    private readonly Mock<IResumenIncentivosFunctionCliente> _mockResumenFunction;
    private readonly Mock<ICalcularIncentivoReglaCliente> _mockCalcularRegla;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerResumenIncentivosOrquestadoCasoDeUso _casoDeUso;

    public ObtenerResumenIncentivosOrquestadoCasoDeUsoPruebasUnitarias()
    {
        _mockParametrizacion = new Mock<IParametrizacionIncentivoRepositorio>();
        _mockResumenFunction = new Mock<IResumenIncentivosFunctionCliente>();
        _mockCalcularRegla = new Mock<ICalcularIncentivoReglaCliente>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ObtenerResumenIncentivosOrquestadoCasoDeUso(
            _mockParametrizacion.Object,
            _mockResumenFunction.Object,
            _mockCalcularRegla.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConParametrizacionRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerResumenIncentivosOrquestadoCasoDeUso(
                null!,
                _mockResumenFunction.Object,
                _mockCalcularRegla.Object,
                _mockLogger.Object));
        Assert.Equal("parametrizacionRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConResumenFunctionClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerResumenIncentivosOrquestadoCasoDeUso(
                _mockParametrizacion.Object,
                null!,
                _mockCalcularRegla.Object,
                _mockLogger.Object));
        Assert.Equal("resumenFunctionCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCalcularReglaClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerResumenIncentivosOrquestadoCasoDeUso(
                _mockParametrizacion.Object,
                _mockResumenFunction.Object,
                null!,
                _mockLogger.Object));
        Assert.Equal("calcularReglaCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerResumenIncentivosOrquestadoCasoDeUso(
                _mockParametrizacion.Object,
                _mockResumenFunction.Object,
                _mockCalcularRegla.Object,
                null!));
        Assert.Equal("loggerPort", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConSolicitudNull_DeberiaLanzarArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _casoDeUso.EjecutarAsync(null!, CancellationToken.None));
    }

    [Fact]
    public async Task EjecutarAsync_ConParametrizacionNoEncontrada_DeberiaLanzarEntidadNoEncontradaException()
    {
        _mockParametrizacion
            .Setup(r => r.ObtenerPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ParametrizacionIncentivoDto?)null);

        var solicitud = new ResumenIncentivosOrquestadoRequest
        {
            IdCompania = Guid.NewGuid().ToString(),
            CodigoIncentivo = "INC99"
        };

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, CancellationToken.None));

        var inner = Assert.IsType<EntidadNoEncontradaException>(ex.InnerException);
        Assert.Contains("Incentivo", inner.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("INC99", inner.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConUnRegistro_DeberiaDevolverItemConDatosApiYResultadoRegla()
    {
        var parametrizacion = new ParametrizacionIncentivoDto
        {
            IdIncentivo = Guid.NewGuid(),
            ApiRuta = "api/resumen-incentivos",
            ApiTipo = "query",
            ApiParametrosEntrada = "idCompania,fechaInicio,fechaFin",
            ApiQuery = "query { ventasResumen { totalVentas } }",
            MapeoApiRegla = new List<MapeoApiReglaDto> { new() { ParametroApi = "TotalVentas", ParametroRegla = "ventas" } },
            Parametros = new List<ParametroIncentivoDto> { new() { Tipo = "REGLA", Parametro = "meta", Valor = "100" } },
            XStageCode = "STG1",
            XPlan = "PLAN1"
        };

        var registroApi = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["TotalVentas"] = 50m,
            ["IdVendedor"] = Guid.NewGuid()
        };

        _mockParametrizacion
            .Setup(r => r.ObtenerPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(parametrizacion);

        _mockResumenFunction
            .Setup(f => f.ObtenerResumenAsync(
                It.IsAny<string>(),
                It.IsAny<IReadOnlyDictionary<string, object?>>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<IReadOnlyDictionary<string, object?>> { registroApi });

        _mockCalcularRegla
            .Setup(c => c.CalcularAsync(It.IsAny<CalcularReglaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CalcularReglaResponse
            {
                Resultado = new Dictionary<string, object?> { ["incentivo"] = 25m }
            });

        var solicitud = new ResumenIncentivosOrquestadoRequest
        {
            IdCompania = Guid.NewGuid().ToString(),
            CodigoIncentivo = "ResumenIncentivos",
            Contexto = new Dictionary<string, object?> { ["fechaInicio"] = DateTime.UtcNow.AddDays(-30) }
        };

        var resultado = await _casoDeUso.EjecutarAsync(solicitud, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        var item = resultado[0];
        Assert.True(item.ContainsKey("TotalVentas"));
        Assert.Equal(50m, item["TotalVentas"]);
        Assert.True(item.ContainsKey("incentivo"));
        Assert.Equal(25m, item["incentivo"]);
    }

    [Fact]
    public async Task EjecutarAsync_ConApiQueRetornaListaVacia_DeberiaDevolverListaVacia()
    {
        var parametrizacion = new ParametrizacionIncentivoDto
        {
            IdIncentivo = Guid.NewGuid(),
            ApiRuta = "api/resumen-incentivos",
            ApiTipo = "query",
            ApiParametrosEntrada = "idCompania",
            MapeoApiRegla = new List<MapeoApiReglaDto>(),
            Parametros = new List<ParametroIncentivoDto>()
        };

        _mockParametrizacion
            .Setup(r => r.ObtenerPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(parametrizacion);

        _mockResumenFunction
            .Setup(f => f.ObtenerResumenAsync(It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, object?>>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<IReadOnlyDictionary<string, object?>>());

        var solicitud = new ResumenIncentivosOrquestadoRequest { IdCompania = Guid.NewGuid().ToString(), CodigoIncentivo = "INC01" };
        var resultado = await _casoDeUso.EjecutarAsync(solicitud, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockCalcularRegla.Verify(c => c.CalcularAsync(It.IsAny<CalcularReglaRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
