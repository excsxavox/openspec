using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarLiquidacionCabeceraSubDetalleDiarioCasoDeUso"/>.
/// </summary>
public class ConsultarLiquidacionCabeceraSubDetalleDiarioCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ILiquidacionCabeceraSubDetalleDiarioRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarLiquidacionCabeceraSubDetalleDiarioCasoDeUso _casoDeUso;

    public ConsultarLiquidacionCabeceraSubDetalleDiarioCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<ILiquidacionCabeceraSubDetalleDiarioRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarLiquidacionCabeceraSubDetalleDiarioCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarLiquidacionCabeceraSubDetalleDiarioCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarLiquidacionCabeceraSubDetalleDiarioCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var request = new LiquidacionTotalesCabeceraConsultaRequest("31/01/2025", "01/01/2025");
        var datos = CrearDatos();
        const int totalRegistros = 12;

        _mockRepositorio
            .Setup(r => r.ConsultarCabeceraSubDetalleDiarioAsync(
                It.IsAny<LiquidacionTotalesCabeceraConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, totalRegistros));

        var resultado = await _casoDeUso.EjecutarAsync(request, 1, 10);

        Assert.Equal(datos, resultado.Datos);
        Assert.Equal(totalRegistros, resultado.TotalRegistros);
        Assert.Equal(1, resultado.Pagina);
        Assert.Equal(10, resultado.TamanoPagina);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarRespuestaCompleta()
    {
        var request = new LiquidacionTotalesCabeceraConsultaRequest("31/01/2025");
        var datos = CrearDatos();

        _mockRepositorio
            .Setup(r => r.ConsultarCabeceraSubDetalleDiarioParaExportarAsync(
                It.IsAny<LiquidacionTotalesCabeceraExportarRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Equal(datos, resultado.Datos);
        Assert.Null(resultado.Pagina);
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaHastaVacia_DeberiaLanzarArgumentException()
    {
        var request = new LiquidacionTotalesCabeceraConsultaRequest("");

        await Assert.ThrowsAsync<ArgumentException>(() => _casoDeUso.EjecutarAsync(request));
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaEnvolverEnErrorOperacionException()
    {
        var request = new LiquidacionTotalesCabeceraConsultaRequest("31/01/2025");
        var excepcion = new InvalidOperationException("db");

        _mockRepositorio
            .Setup(r => r.ConsultarCabeceraSubDetalleDiarioAsync(
                It.IsAny<LiquidacionTotalesCabeceraConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 10));

        Assert.Contains("Error al consultar liquidación cabecera sub detalle diario", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
    }

    private static List<LiquidacionCabeceraSubDetalleDiarioItemDto> CrearDatos()
    {
        return
        [
            new LiquidacionCabeceraSubDetalleDiarioItemDto
            {
                IdEmpresa = 42,
                NombreEmpresa = "Empresa",
                IdProducto = 1,
                IdGrupoProducto = 10,
                IdPlanProducto = 156,
                Producto = "Prod",
                PlanesVendido = 3,
                Tarifa = "A / B",
                FechaAnio = "2025-01",
                FechaDesde = new DateTime(2025, 1, 1),
                FechaHasta = new DateTime(2025, 1, 31)
            }
        ];
    }
}
