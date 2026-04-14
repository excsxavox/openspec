using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Venta.v1;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Contratos;

namespace SaludSa.Ventas.Api.PruebasUnitarias.PuntosFinales.Venta.v1;

/// <summary>
/// Pruebas unitarias para <see cref="VentasMetricasControlador"/>.
/// </summary>
public class VentasMetricasControladorPruebasUnitarias
{
    private readonly Mock<ILoggerPort> _mockLogger = new();
    private readonly Mock<IConsultarMetricasVentasDashboardCasoDeUso> _mockMetricas = new();

    private VentasMetricasControlador CrearControlador() =>
        new(_mockLogger.Object, _mockMetricas.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

    /// <summary>
    /// Flujo exitoso: delega al caso de uso y responde 200.
    /// </summary>
    [Fact]
    public async Task ObtenerMetricas_DeberiaInvocarCasoDeUsoYRetornarOk()
    {
        var dto = new MetricasVentasDashboardDto(null, 1, 2, 3, 10, null, null);
        _mockMetricas
            .Setup(m => m.EjecutarAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var controlador = CrearControlador();
        var resultado = await controlador.ObtenerMetricas(CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
        _mockMetricas.Verify(
            m => m.EjecutarAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Si el caso de uso falla, el controlador registra y devuelve error estructurado.
    /// </summary>
    [Fact]
    public async Task ObtenerMetricas_ConExcepcionEnCasoDeUso_DeberiaRetornarError()
    {
        _mockMetricas
            .Setup(m => m.EjecutarAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("fallo"));

        var controlador = CrearControlador();
        var resultado = await controlador.ObtenerMetricas(CancellationToken.None);

        Assert.IsAssignableFrom<ObjectResult>(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
