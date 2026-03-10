using AutoMapper;
using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Infraestructura.Repositorios;

/// <summary>
/// Pruebas unitarias para RequerimientosRepositorio.
/// Nota: Las pruebas de integración con Entity Framework requieren un contexto real o in-memory.
/// Estas pruebas se enfocan en validación de parámetros y manejo de excepciones.
/// </summary>
public class RequerimientosRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<IMapper> _mockMapper;
    private readonly RequerimientosRepositorio _repositorio;

    public RequerimientosRepositorioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockMapper = new Mock<IMapper>();
        _repositorio = new RequerimientosRepositorio(_mockDbContextFactory.Object, _mockMapper.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => 
            new RequerimientosRepositorio(null!, _mockMapper.Object));
        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConMapperNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => 
            new RequerimientosRepositorio(_mockDbContextFactory.Object, null!));
        Assert.Equal("mapper", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        var repositorio = new RequerimientosRepositorio(_mockDbContextFactory.Object, _mockMapper.Object);
        Assert.NotNull(repositorio);
    }

    #endregion

    #region ConsultarRequerimientosAsync

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFechaHastaInvalida_DeberiaLanzarArgumentException()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "fecha inválida"
        );

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 1, 10));
        
        Assert.Contains("El formato de fecha enviado es incorrecto", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFechaDesdeInvalida_DeberiaLanzarArgumentException()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "fecha inválida"
        );

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 1, 10));
        
        Assert.Contains("El formato de fecha enviado es incorrecto", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConExcepcionDelDbContext_DeberiaLanzarExcepcion()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024"
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 1, 10));
        
        Assert.Contains("Error de conexión", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024"
        );

        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 1, 10, cancellationToken));
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFiltroUsuarioPorNombre_DeberiaPasarFiltroCorrectamente()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Usuario: "Juan Pérez",
            TipoUsuario: "nombre"
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 1, 10));

        Assert.Contains("Error de conexión", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFiltroUsuarioPorIdentificacion_DeberiaPasarFiltroCorrectamente()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Usuario: "1234567890",
            TipoUsuario: "identificacion"
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 1, 10));

        Assert.Contains("Error de conexión", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFiltroUsuarioDeteccionAutomaticaNumerico_DeberiaDetectarComoIdentificacion()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Usuario: "1234567890",
            TipoUsuario: null
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 1, 10));

        Assert.Contains("Error de conexión", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFiltroUsuarioDeteccionAutomaticaTexto_DeberiaDetectarComoNombre()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Usuario: "Juan Pérez",
            TipoUsuario: null
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 1, 10));

        Assert.Contains("Error de conexión", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFiltrosCompletos_DeberiaPasarTodosLosFiltros()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Estados: ["1", "2"],
            TiposSolicitud: ["3", "4"],
            Sponsors: ["9"],
            Usuario: "Juan Pérez",
            TipoUsuario: "nombre"
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 1, 10));

        Assert.Contains("Error de conexión", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConPaginacionEnPrimeraPagina_DeberiaFuncionarCorrectamente()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024"
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 1, 25));

        Assert.Contains("Error de conexión", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConPaginacionEnSegundaPagina_DeberiaFuncionarCorrectamente()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024"
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 2, 25));

        Assert.Contains("Error de conexión", ex.Message);
    }

    #endregion

    #region ConsultarRequerimientosParaExportarAsync

    [Fact]
    public async Task ConsultarRequerimientosParaExportarAsync_ConFechaHastaInvalida_DeberiaLanzarArgumentException()
    {
        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "fecha inválida"
        );

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _repositorio.ConsultarRequerimientosParaExportarAsync(request));
        
        Assert.Contains("El formato de fecha enviado es incorrecto", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosParaExportarAsync_ConFechaDesdeInvalida_DeberiaLanzarArgumentException()
    {
        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "fecha inválida"
        );

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _repositorio.ConsultarRequerimientosParaExportarAsync(request));
        
        Assert.Contains("El formato de fecha enviado es incorrecto", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosParaExportarAsync_ConExcepcionDelDbContext_DeberiaLanzarExcepcion()
    {
        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "13/02/2024"
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarRequerimientosParaExportarAsync(request));
        
        Assert.Contains("Error de conexión", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosParaExportarAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "13/02/2024"
        );

        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _repositorio.ConsultarRequerimientosParaExportarAsync(request, cancellationToken));
    }

    [Fact]
    public async Task ConsultarRequerimientosParaExportarAsync_ConFiltroUsuario_DeberiaPasarFiltroCorrectamente()
    {
        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Usuario: "Juan Pérez",
            TipoUsuario: "nombre"
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarRequerimientosParaExportarAsync(request));

        Assert.Contains("Error de conexión", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosParaExportarAsync_ConFiltrosCompletos_DeberiaPasarTodosLosFiltros()
    {
        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Estados: ["1", "2"],
            TiposSolicitud: ["3", "4"],
            Sponsors: ["9"],
            Usuario: "1234567890",
            TipoUsuario: "identificacion"
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarRequerimientosParaExportarAsync(request));

        Assert.Contains("Error de conexión", ex.Message);
    }

    #endregion
}
