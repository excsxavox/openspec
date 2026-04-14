using Moq;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.PlantillasCertificado;

/// <summary>
/// Pruebas unitarias para ObtenerPlantillasCertificadoCasoDeUso.
/// </summary>
public class ObtenerPlantillasCertificadoCasoDeUsoPruebasUnitarias
{
    [Fact]
    public void Constructor_DeberiaInstanciarseCorrectamente()
    {
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new ObtenerPlantillasCertificadoCasoDeUso(mockAffinity.Object, mockLogger.Object);
        Assert.NotNull(casoDeUso);
    }

    [Fact]
    public async Task EjecutarAsync_ConPlantillasEnAffinity_DeberiaRetornarExito()
    {
        var plantillas = new List<string> { "<html>Plantilla 1</html>", "<html>Plantilla 2</html>" };
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockLogger = new Mock<ILoggerPort>();
        mockAffinity.Setup(a => a.ObtenerPlantillasCertificadoAsync(1, 2, 3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(plantillas);

        var casoDeUso = new ObtenerPlantillasCertificadoCasoDeUso(mockAffinity.Object, mockLogger.Object);
        var request = new ObtenerPlantillasCertificadoRequest(ClientTypeId: 1, PlanId: 2, PaymentTypeId: 3);
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.PlantillasHtml);
        Assert.Equal(2, resultado.PlantillasHtml.Count);
        mockLogger.Verify(
            l => l.Info(
                It.Is<string>(m => m.Contains("Obteniendo plantillas", StringComparison.OrdinalIgnoreCase)),
                It.Is<Dictionary<string, string>>(d =>
                    d["ClientTypeId"] == "1" && d["PlanId"] == "2" && d["PaymentTypeId"] == "3")),
            Times.Once);
        mockLogger.Verify(
            l => l.Info(
                It.Is<string>(m => m.Contains("obtenidas exitosamente", StringComparison.OrdinalIgnoreCase)),
                It.Is<Dictionary<string, string>>(d => d["Cantidad"] == "2")),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_SinPlantillas_DeberiaRetornarFallo()
    {
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockLogger = new Mock<ILoggerPort>();
        mockAffinity.Setup(a => a.ObtenerPlantillasCertificadoAsync(1, 2, 3, It.IsAny<CancellationToken>()))
            .ReturnsAsync((List<string>?)null);

        var casoDeUso = new ObtenerPlantillasCertificadoCasoDeUso(mockAffinity.Object, mockLogger.Object);
        var request = new ObtenerPlantillasCertificadoRequest(1, 2, 3);
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.NotNull(resultado.MensajeError);
        Assert.Contains("No se encontraron", resultado.MensajeError);
        mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("No se encontraron plantillas", StringComparison.OrdinalIgnoreCase)),
                It.Is<Dictionary<string, string>>(d =>
                    d["ClientTypeId"] == "1" && d["PlanId"] == "2" && d["PaymentTypeId"] == "3")),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConListaVacia_DeberiaRetornarFallo()
    {
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockLogger = new Mock<ILoggerPort>();
        mockAffinity.Setup(a => a.ObtenerPlantillasCertificadoAsync(1, 2, 3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string>());

        var casoDeUso = new ObtenerPlantillasCertificadoCasoDeUso(mockAffinity.Object, mockLogger.Object);
        var request = new ObtenerPlantillasCertificadoRequest(1, 2, 3);
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("No se encontraron plantillas", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarFallo()
    {
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockLogger = new Mock<ILoggerPort>();
        mockAffinity.Setup(a => a.ObtenerPlantillasCertificadoAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Affinity no disponible"));

        var casoDeUso = new ObtenerPlantillasCertificadoCasoDeUso(mockAffinity.Object, mockLogger.Object);
        var request = new ObtenerPlantillasCertificadoRequest(1, 2, 3);
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("Affinity no disponible", resultado.MensajeError, StringComparison.Ordinal);
        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("plantillas de certificado", StringComparison.OrdinalIgnoreCase) && m.Contains("Affinity", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d =>
                    d["ClientTypeId"] == "1" && d["PlanId"] == "2" && d["PaymentTypeId"] == "3")),
            Times.Once);
    }
}
