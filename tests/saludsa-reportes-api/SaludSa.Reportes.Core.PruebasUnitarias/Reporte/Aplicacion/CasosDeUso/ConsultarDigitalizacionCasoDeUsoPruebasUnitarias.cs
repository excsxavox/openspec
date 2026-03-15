using Moq;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using System.Text.Json;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarDigitalizacionCasoDeUso"/>.
/// </summary>
public class ConsultarDigitalizacionCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IDigitalizacionRepositorio> _mockRepositorio;
    private readonly ConsultarDigitalizacionCasoDeUso _casoDeUso;

    public ConsultarDigitalizacionCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IDigitalizacionRepositorio>();
        _casoDeUso = new ConsultarDigitalizacionCasoDeUso(_mockRepositorio.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDigitalizacionCasoDeUso(null!));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var request = CrearRequestValido();
        var datos = CrearDatosDigitalizacion();
        const int totalRegistros = 100;
        const int pagina = 1;
        const int tamanoPagina = 25;

        _mockRepositorio
            .Setup(r => r.ConsultarDigitalizacionAsync(
                It.IsAny<ReporteDigitalizacionConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, totalRegistros));

        var resultado = await _casoDeUso.EjecutarAsync(request, pagina, tamanoPagina);

        Assert.NotNull(resultado);
        Assert.Equal(datos, resultado.Datos);
        Assert.Equal(totalRegistros, resultado.TotalRegistros);
        Assert.Equal(pagina, resultado.Pagina);
        Assert.Equal(tamanoPagina, resultado.TamanoPagina);
        Assert.True(resultado.EsPaginada);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarRespuestaCompleta()
    {
        var request = CrearRequestValido();
        var datos = CrearDatosDigitalizacion();

        _mockRepositorio
            .Setup(r => r.ConsultarDigitalizacionParaExportarAsync(
                It.IsAny<ReporteDigitalizacionExportarRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(datos, resultado.Datos);
        Assert.False(resultado.EsPaginada);
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaHastaVacia_DeberiaLanzarArgumentException()
    {
        var request = new ReporteDigitalizacionConsultaRequest(
            FechaHasta: "",
            FechaDesde: "01/02/2024");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaHastaNull_DeberiaLanzarArgumentException()
    {
        var request = new ReporteDigitalizacionConsultaRequest(
            FechaHasta: null!,
            FechaDesde: "01/02/2024");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaEnvolverEnErrorOperacionException()
    {
        var request = CrearRequestValido();
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockRepositorio
            .Setup(r => r.ConsultarDigitalizacionAsync(
                It.IsAny<ReporteDigitalizacionConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));

        Assert.Contains("Error al consultar digitalización", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
    }

    [Fact]
    public async Task EjecutarAsync_ConCancellationTokenCancelado_DeberiaLanzarErrorOperacionException()
    {
        var request = CrearRequestValido();
        var cancellationToken = new CancellationToken(true);

        _mockRepositorio
            .Setup(r => r.ConsultarDigitalizacionAsync(
                It.IsAny<ReporteDigitalizacionConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25, cancellationToken));

        Assert.Contains("Error al consultar digitalización", ex.Message);
        Assert.IsType<OperationCanceledException>(ex.InnerException);
    }

    [Fact]
    public async Task EjecutarAsync_ConFiltrosZonificacion_DeberiaPasarFiltrosAlRepositorio()
    {
        var request = new ReporteDigitalizacionConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Productos: null,
            Planes: null,
            Sponsors: null,
            Estado: null,
            IdentificacionTitular: null,
            Documentos: null,
            Region: new List<string> { "144" },
            Zona: new List<string> { "193" },
            Agencia: new List<string> { "657" },
            Asesor: new List<string> { "guid-asesor-id" },
            GruposProducto: null,
            SeleccionadoTodos: null);

        var datos = CrearDatosDigitalizacion();
        const int totalRegistros = 50;
        const int pagina = 1;
        const int tamanoPagina = 25;

        _mockRepositorio
            .Setup(r => r.ConsultarDigitalizacionAsync(
                It.Is<ReporteDigitalizacionConsultaRequest>(req =>
                    req.Region != null && req.Region.Contains("144") &&
                    req.Zona != null && req.Zona.Contains("193") &&
                    req.Agencia != null && req.Agencia.Contains("657") &&
                    req.Asesor != null && req.Asesor.Contains("guid-asesor-id")),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, totalRegistros));

        var resultado = await _casoDeUso.EjecutarAsync(request, pagina, tamanoPagina);

        Assert.NotNull(resultado);
        Assert.Equal(datos, resultado.Datos);
        Assert.Equal(totalRegistros, resultado.TotalRegistros);
        _mockRepositorio.Verify(
            r => r.ConsultarDigitalizacionAsync(
                It.Is<ReporteDigitalizacionConsultaRequest>(req =>
                    req.Region != null && req.Region.Contains("144") &&
                    req.Zona != null && req.Zona.Contains("193") &&
                    req.Agencia != null && req.Agencia.Contains("657") &&
                    req.Asesor != null && req.Asesor.Contains("guid-asesor-id")),
                pagina,
                tamanoPagina,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacionConFiltrosZonificacion_DeberiaConsolidarEnFiltrosDinamicos()
    {
        var request = new ReporteDigitalizacionConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Productos: null,
            Planes: null,
            Sponsors: null,
            Estado: null,
            IdentificacionTitular: null,
            Documentos: null,
            Region: new List<string> { "144" },
            Zona: new List<string> { "193" },
            Agencia: new List<string> { "657" },
            Asesor: new List<string> { "guid-asesor-id" },
            GruposProducto: null,
            SeleccionadoTodos: null);

        var datos = CrearDatosDigitalizacion();

        _mockRepositorio
            .Setup(r => r.ConsultarDigitalizacionParaExportarAsync(
                It.IsAny<ReporteDigitalizacionExportarRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(datos, resultado.Datos);
        Assert.False(resultado.EsPaginada);
        _mockRepositorio.Verify(
            r => r.ConsultarDigitalizacionParaExportarAsync(
                It.Is<ReporteDigitalizacionExportarRequest>(req =>
                    req.Region == null && req.Zona == null && req.Agencia == null && req.Asesor == null &&
                    FiltrosDinamicosContiene(req.FiltrosDinamicos, "region", "144") &&
                    FiltrosDinamicosContiene(req.FiltrosDinamicos, "zona", "193") &&
                    FiltrosDinamicosContiene(req.FiltrosDinamicos, "agencia", "657") &&
                    FiltrosDinamicosContiene(req.FiltrosDinamicos, "asesor", "guid-asesor-id")),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacionConSeleccionadoTodosRegion_NoDeberiaAgregarRegionAFiltrosDinamicos()
    {
        var request = new ReporteDigitalizacionConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Productos: null,
            Planes: null,
            Sponsors: null,
            Estado: null,
            IdentificacionTitular: null,
            Documentos: null,
            Region: new List<string> { "144" },
            Zona: null,
            Agencia: null,
            Asesor: null,
            GruposProducto: null,
            SeleccionadoTodos: new List<string> { "region" });

        var datos = CrearDatosDigitalizacion();

        _mockRepositorio
            .Setup(r => r.ConsultarDigitalizacionParaExportarAsync(
                It.IsAny<ReporteDigitalizacionExportarRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.False(resultado.EsPaginada);
        _mockRepositorio.Verify(
            r => r.ConsultarDigitalizacionParaExportarAsync(
                It.Is<ReporteDigitalizacionExportarRequest>(req =>
                    req.Region == null && (req.FiltrosDinamicos == null || !req.FiltrosDinamicos.ContainsKey("region"))),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacionConFiltrosDinamicosExistentes_DeberiaMantenerYAgregarZonificacion()
    {
        var filtrosExistentes = new Dictionary<string, JsonElement>
        {
            ["otroFiltro"] = JsonSerializer.SerializeToElement("valor")
        };
        var request = new ReporteDigitalizacionConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Productos: null,
            Planes: null,
            Sponsors: null,
            Estado: null,
            IdentificacionTitular: null,
            Documentos: null,
            Region: new List<string> { "144" },
            Zona: null,
            Agencia: null,
            Asesor: null,
            GruposProducto: null,
            SeleccionadoTodos: null)
        {
            FiltrosDinamicos = filtrosExistentes
        };

        var datos = CrearDatosDigitalizacion();

        _mockRepositorio
            .Setup(r => r.ConsultarDigitalizacionParaExportarAsync(
                It.IsAny<ReporteDigitalizacionExportarRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.False(resultado.EsPaginada);
        _mockRepositorio.Verify(
            r => r.ConsultarDigitalizacionParaExportarAsync(
                It.Is<ReporteDigitalizacionExportarRequest>(req =>
                    req.FiltrosDinamicos != null &&
                    req.FiltrosDinamicos.ContainsKey("otroFiltro") &&
                    FiltrosDinamicosContiene(req.FiltrosDinamicos, "region", "144")),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static bool FiltrosDinamicosContiene(Dictionary<string, JsonElement>? filtros, string clave, string valor)
    {
        if (filtros == null || !filtros.TryGetValue(clave, out var e))
            return false;
        try
        {
            var lista = JsonSerializer.Deserialize<List<string>>(e.GetRawText());
            return lista != null && lista.Contains(valor);
        }
        catch
        {
            return false;
        }
    }

    private static ReporteDigitalizacionConsultaRequest CrearRequestValido()
    {
        return new ReporteDigitalizacionConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
    }

    private static List<ReporteDigitalizacionItemDto> CrearDatosDigitalizacion()
    {
        return
        [
            new ReporteDigitalizacionItemDto(
                NumeroCertificado: "CERT-001",
                IdentificacionTitular: "1234567890",
                NombreTitular: "Test Usuario",
                FechaDigitalizacion: "01/02/2024",
                FechaVenta: "01/02/2024",
                Estado: "Digitalizado",
                Sponsor: "Sponsor Test",
                Sucursal: "Sucursal Test",
                Producto: "Producto Test",
                Plan: "Plan Test")
        ];
    }
}
