using Moq;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarRequerimientosCasoDeUso"/>.
/// </summary>
public class ConsultarRequerimientosCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IRequerimientosRepositorio> _mockRepositorio;
    private readonly ConsultarRequerimientosCasoDeUso _casoDeUso;

    public ConsultarRequerimientosCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IRequerimientosRepositorio>();
        _casoDeUso = new ConsultarRequerimientosCasoDeUso(_mockRepositorio.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarRequerimientosCasoDeUso(null!));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var request = CrearRequestValido();
        var datos = CrearDatosRequerimientos();
        const int totalRegistros = 50;
        const int pagina = 1;
        const int tamanoPagina = 25;

        _mockRepositorio
            .Setup(r => r.ConsultarRequerimientosAsync(
                It.IsAny<ReporteRequerimientosConsultaRequest>(),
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
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarRespuestaCompleta()
    {
        var request = CrearRequestValido();
        var datos = CrearDatosRequerimientos();

        _mockRepositorio
            .Setup(r => r.ConsultarRequerimientosParaExportarAsync(
                It.IsAny<ReporteRequerimientosExportarRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(datos, resultado.Datos);
        Assert.Null(resultado.Pagina);
        Assert.Null(resultado.TamanoPagina);
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaHastaVacia_DeberiaLanzarArgumentException()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "",
            FechaDesde: "01/02/2024");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request));
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaHastaNull_DeberiaLanzarArgumentException()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: null!,
            FechaDesde: "01/02/2024");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request));
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaEnvolverEnInvalidOperationException()
    {
        var request = CrearRequestValido();
        var excepcion = new InvalidOperationException("Error de base de datos");

        _mockRepositorio
            .Setup(r => r.ConsultarRequerimientosAsync(
                It.IsAny<ReporteRequerimientosConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));

        Assert.Contains("Error al consultar requerimientos", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
    }

    [Fact]
    public async Task EjecutarAsync_ConFiltrosCompletos_DeberiaPasarFiltrosAlRepositorio()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Estados: new List<string> { "PROCESO", "RESUELTO" },
            TiposSolicitud: new List<string> { "TIPO1", "TIPO2" },
            Sponsors: new List<string> { "1", "2" });
        var datos = CrearDatosRequerimientos();
        const int totalRegistros = 10;

        _mockRepositorio
            .Setup(r => r.ConsultarRequerimientosAsync(
                It.Is<ReporteRequerimientosConsultaRequest>(req =>
                    req.Estados != null && req.Estados.Count == 2 &&
                    req.TiposSolicitud != null && req.TiposSolicitud.Count == 2 &&
                    req.Sponsors != null && req.Sponsors.Count == 2),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, totalRegistros));

        var resultado = await _casoDeUso.EjecutarAsync(request, 1, 25);

        Assert.NotNull(resultado);
        _mockRepositorio.Verify(
            r => r.ConsultarRequerimientosAsync(
                It.Is<ReporteRequerimientosConsultaRequest>(req =>
                    req.Estados != null && req.Estados.Count == 2),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConFiltroUsuario_DeberiaPasarUsuarioYTipoUsuarioAlRepositorio()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Usuario: "Juan Pérez",
            TipoUsuario: "nombre");
        var datos = CrearDatosRequerimientos();
        const int totalRegistros = 5;

        _mockRepositorio
            .Setup(r => r.ConsultarRequerimientosAsync(
                It.Is<ReporteRequerimientosConsultaRequest>(req =>
                    req.Usuario == "Juan Pérez" &&
                    req.TipoUsuario == "nombre"),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, totalRegistros));

        var resultado = await _casoDeUso.EjecutarAsync(request, 1, 25);

        Assert.NotNull(resultado);
        Assert.Equal(datos, resultado.Datos);
        _mockRepositorio.Verify(
            r => r.ConsultarRequerimientosAsync(
                It.Is<ReporteRequerimientosConsultaRequest>(req =>
                    req.Usuario == "Juan Pérez" &&
                    req.TipoUsuario == "nombre"),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_ConFiltroUsuario_DeberiaPasarUsuarioYTipoUsuarioAlExportarRequest()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Usuario: "1234567890",
            TipoUsuario: "identificacion");
        var datos = CrearDatosRequerimientos();

        _mockRepositorio
            .Setup(r => r.ConsultarRequerimientosParaExportarAsync(
                It.Is<ReporteRequerimientosExportarRequest>(req =>
                    req.Usuario == "1234567890" &&
                    req.TipoUsuario == "identificacion"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(datos, resultado.Datos);
        _mockRepositorio.Verify(
            r => r.ConsultarRequerimientosParaExportarAsync(
                It.Is<ReporteRequerimientosExportarRequest>(req =>
                    req.Usuario == "1234567890" &&
                    req.TipoUsuario == "identificacion"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConFiltrosDinamicos_SinPaginacion_DeberiaPasarFiltrosDinamicosAlExportarRequest()
    {
        var filtrosDinamicos = new Dictionary<string, System.Text.Json.JsonElement>();
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024")
        {
            FiltrosDinamicos = filtrosDinamicos
        };
        var datos = CrearDatosRequerimientos();

        _mockRepositorio
            .Setup(r => r.ConsultarRequerimientosParaExportarAsync(
                It.Is<ReporteRequerimientosExportarRequest>(req =>
                    req.FiltrosDinamicos == filtrosDinamicos),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        _mockRepositorio.Verify(
            r => r.ConsultarRequerimientosParaExportarAsync(
                It.Is<ReporteRequerimientosExportarRequest>(req =>
                    req.FiltrosDinamicos == filtrosDinamicos),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConTitularSinFechas_DeberiaLlamarAlRepositorioCorrectamente()
    {
        // Arrange
        var request = new ReporteRequerimientosConsultaRequest(
            Usuario: "1712345678",
            TipoUsuario: "identificacion"
        );
        var datos = CrearDatosRequerimientos();
        
        _mockRepositorio
            .Setup(r => r.ConsultarRequerimientosAsync(
                It.IsAny<ReporteRequerimientosConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, 1));

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(request, 1, 10);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(1, resultado.TotalRegistros);
        _mockRepositorio.Verify(r => r.ConsultarRequerimientosAsync(
            It.Is<ReporteRequerimientosConsultaRequest>(req => 
                req.Usuario == "1712345678" && 
                req.FechaHasta == null && 
                req.FechaDesde == null),
            1, 10, It.IsAny<CancellationToken>()), Times.Once);
    }

    private static ReporteRequerimientosConsultaRequest CrearRequestValido()
    {
        return new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
    }

    private static List<ReporteRequerimientosItemDto> CrearDatosRequerimientos()
    {
        return
        [
            new ReporteRequerimientosItemDto(
                Solicitud: Guid.NewGuid().ToString(),
                TipoSolicitud: "Tipo Test",
                Estado: "PROCESO",
                IdEstado: "PROCESO",
                IdTipoEvento: "EVENTO1",
                IdentificacionSolicitante: "1234567890",
                NombreSolicitante: "Test Solicitante",
                TelefonoSolicitante: "0999999999",
                RelacionTitular: "Titular",
                IdentificacionTitular: "1712345678",
                NombreTutular: "Nombre Titular Test",
                Producto: "Producto Test",
                Plan: "Plan Test",
                EjecutivoAtencion: "Ejecutivo Test",
                IdSponsor: "1",
                Sponsor: "Sponsor Test",
                FechaNotificacionRequerimiento: "01/02/2024 10:00:00",
                IdGestorSolicitud: Guid.NewGuid().ToString(),
                GestorSolicitud: "Gestor Test",
                Observacion: "Observación de prueba",
                ObservacionFechaUsuario: "01/02/2024 - Usuario Test")
        ];
    }
}
