using Moq;
using Reportes.Aplicacion.CasosDeUso.Providers;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Pruebas unitarias para <see cref="ReporteRequerimientosDataProvider"/>.
/// </summary>
public class ReporteRequerimientosDataProviderPruebasUnitarias
{
    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteRequerimientosDataProvider(null!));

        Assert.Equal("consultarRequerimientosCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void NombreReporte_DeberiaSerReporteDeRequerimientos()
    {
        var mockRepo = new Mock<IRequerimientosRepositorio>();
        var casoDeUso = new ConsultarRequerimientosCasoDeUso(mockRepo.Object);
        var provider = new ReporteRequerimientosDataProvider(casoDeUso);

        Assert.Equal("REPORTE DE REQUERIMIENTOS", provider.NombreReporte);
    }

    [Fact]
    public async Task ObtenerDatosAsync_ConRequestValido_DeberiaRetornarDatos()
    {
        var mockRepo = new Mock<IRequerimientosRepositorio>();
        var casoDeUso = new ConsultarRequerimientosCasoDeUso(mockRepo.Object);
        var provider = new ReporteRequerimientosDataProvider(casoDeUso);

        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");

        var datosEsperados = new List<ReporteRequerimientosItemDto>
        {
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
        };

        var respuestaCasoDeUso = new RespuestaConsultaRepositorio<ReporteRequerimientosItemDto>
        {
            Datos = datosEsperados,
            TotalRegistros = 1
        };

        mockRepo
            .Setup(r => r.ConsultarRequerimientosParaExportarAsync(
                It.IsAny<ReporteRequerimientosExportarRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosEsperados);

        var resultado = await provider.ObtenerDatosAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(datosEsperados, resultado);
        Assert.Single(resultado);
    }

    [Fact]
    public async Task ObtenerDatosAsync_ConFiltroUsuario_DeberiaPasarUsuarioYTipoUsuarioAlCasoDeUso()
    {
        var mockRepo = new Mock<IRequerimientosRepositorio>();
        var casoDeUso = new ConsultarRequerimientosCasoDeUso(mockRepo.Object);
        var provider = new ReporteRequerimientosDataProvider(casoDeUso);

        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Usuario: "Juan Pérez",
            TipoUsuario: "nombre");

        var datosEsperados = new List<ReporteRequerimientosItemDto>();

        mockRepo
            .Setup(r => r.ConsultarRequerimientosParaExportarAsync(
                It.Is<ReporteRequerimientosExportarRequest>(req =>
                    req.Usuario == "Juan Pérez" &&
                    req.TipoUsuario == "nombre"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosEsperados);

        var resultado = await provider.ObtenerDatosAsync(request);

        Assert.NotNull(resultado);
        mockRepo.Verify(
            r => r.ConsultarRequerimientosParaExportarAsync(
                It.Is<ReporteRequerimientosExportarRequest>(req =>
                    req.Usuario == "Juan Pérez" &&
                    req.TipoUsuario == "nombre"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDatosAsync_ConFiltrosCompletos_DeberiaPasarTodosLosFiltrosAlCasoDeUso()
    {
        var mockRepo = new Mock<IRequerimientosRepositorio>();
        var casoDeUso = new ConsultarRequerimientosCasoDeUso(mockRepo.Object);
        var provider = new ReporteRequerimientosDataProvider(casoDeUso);

        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Estados: ["1", "2"],
            TiposSolicitud: ["3", "4"],
            Sponsors: ["9"],
            Usuario: "1234567890",
            TipoUsuario: "identificacion");

        var datosEsperados = new List<ReporteRequerimientosItemDto>();

        mockRepo
            .Setup(r => r.ConsultarRequerimientosParaExportarAsync(
                It.Is<ReporteRequerimientosExportarRequest>(req =>
                    req.Estados != null && req.Estados.Count == 2 &&
                    req.TiposSolicitud != null && req.TiposSolicitud.Count == 2 &&
                    req.Sponsors != null && req.Sponsors.Count == 1 &&
                    req.Usuario == "1234567890" &&
                    req.TipoUsuario == "identificacion"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosEsperados);

        var resultado = await provider.ObtenerDatosAsync(request);

        Assert.NotNull(resultado);
        mockRepo.Verify(
            r => r.ConsultarRequerimientosParaExportarAsync(
                It.Is<ReporteRequerimientosExportarRequest>(req =>
                    req.Estados != null && req.Estados.Count == 2 &&
                    req.TiposSolicitud != null && req.TiposSolicitud.Count == 2 &&
                    req.Sponsors != null && req.Sponsors.Count == 1 &&
                    req.Usuario == "1234567890" &&
                    req.TipoUsuario == "identificacion"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
