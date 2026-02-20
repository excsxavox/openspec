using Moq;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Entidades;
using Reportes.Dominio.Repositorios;
using ReporteEntidad = Reportes.Dominio.Entidades.Reporte;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="CrearReporteCasoUso"/>.
/// </summary>
public class CrearReporteCasoUsoPruebasUnitarias
{
    private readonly Mock<IReporteRepositorio> _mockRepositorio;
    private readonly CrearReporteCasoUso _casoDeUso;

    public CrearReporteCasoUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IReporteRepositorio>();
        _casoDeUso = new CrearReporteCasoUso(_mockRepositorio.Object);
    }

    [Fact]
    public async Task EjecutarAsync_ConDtoValido_DeberiaCrearReporteYRetornarDto()
    {
        var dto = new CrearReporteDto(
            Titulo: "Reporte Test",
            Descripcion: "Descripción Test");

        _mockRepositorio
            .Setup(r => r.AgregarAsync(
                It.IsAny<ReporteEntidad>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var resultado = await _casoDeUso.EjecutarAsync(dto);

        Assert.NotNull(resultado);
        Assert.Equal("Reporte Test", resultado.Titulo);
        Assert.Equal("Descripción Test", resultado.Descripcion);
        Assert.NotEqual(Guid.Empty, resultado.Id);
        Assert.Equal("Pendiente", resultado.Estado);
        Assert.NotEqual(default(DateTime), resultado.FechaCreacion);
        Assert.Null(resultado.FechaGeneracion);

        _mockRepositorio.Verify(
            r => r.AgregarAsync(
                It.Is<ReporteEntidad>(reporte =>
                    reporte.Titulo == "Reporte Test" &&
                    reporte.Descripcion == "Descripción Test" &&
                    reporte.Estado == "Pendiente"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaPropagarExcepcion()
    {
        var dto = new CrearReporteDto(
            Titulo: "Reporte Test",
            Descripcion: "Descripción Test");

        var excepcion = new InvalidOperationException("Error de base de datos");

        _mockRepositorio
            .Setup(r => r.AgregarAsync(
                It.IsAny<ReporteEntidad>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(dto));

        Assert.Equal("Error de base de datos", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var dto = new CrearReporteDto(
            Titulo: "Reporte Test",
            Descripcion: "Descripción Test");

        var cancellationToken = new CancellationToken(true);

        _mockRepositorio
            .Setup(r => r.AgregarAsync(
                It.IsAny<ReporteEntidad>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _casoDeUso.EjecutarAsync(dto, cancellationToken));
    }

    [Fact]
    public async Task EjecutarAsync_DeberiaAsignarIdUnico()
    {
        var dto = new CrearReporteDto(
            Titulo: "Reporte Test",
            Descripcion: "Descripción Test");

        _mockRepositorio
            .Setup(r => r.AgregarAsync(
                It.IsAny<ReporteEntidad>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var resultado1 = await _casoDeUso.EjecutarAsync(dto);
        var resultado2 = await _casoDeUso.EjecutarAsync(dto);

        Assert.NotEqual(resultado1.Id, resultado2.Id);
    }
}
