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
        Assert.Contains("Error interno", resultado.MensajeError);
    }
}
