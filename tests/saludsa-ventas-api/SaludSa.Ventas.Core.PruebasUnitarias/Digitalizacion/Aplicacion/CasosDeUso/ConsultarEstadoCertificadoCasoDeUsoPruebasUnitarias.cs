using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Digitalizacion.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarEstadoCertificadoCasoDeUso.
/// Nota: Este caso de uso utiliza ILogger en lugar de ILoggerPort.
/// </summary>
public class ConsultarEstadoCertificadoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioAlmacenamientoArchivo> _mockAlmacenamiento;
    private readonly Mock<ILogger<ConsultarEstadoCertificadoCasoDeUso>> _mockLogger;
    private readonly ConsultarEstadoCertificadoCasoDeUso _casoDeUso;

    public ConsultarEstadoCertificadoCasoDeUsoPruebasUnitarias()
    {
        _mockAlmacenamiento = new Mock<IServicioAlmacenamientoArchivo>();
        _mockLogger = new Mock<ILogger<ConsultarEstadoCertificadoCasoDeUso>>();
        _casoDeUso = new ConsultarEstadoCertificadoCasoDeUso(
            _mockAlmacenamiento.Object,
            _mockLogger.Object);
    }

    [Fact]
    public async Task EjecutarAsync_ConCertificadoNoExistente_DeberiaRetornarNoCargado()
    {
        var idCertificado = Guid.NewGuid();

        _mockAlmacenamiento
            .Setup(s => s.ObtenerRutaBase(It.IsAny<long>()))
            .Returns(Path.GetTempPath());

        var resultado = await _casoDeUso.EjecutarAsync(idCertificado);

        Assert.False(resultado.EsFallido);
        Assert.NotNull(resultado.Valor);
        Assert.False(resultado.Valor!.EstaCargado);
        Assert.Equal(idCertificado, resultado.Valor.IdCertificado);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarFallo()
    {
        var idCertificado = Guid.NewGuid();

        _mockAlmacenamiento
            .Setup(s => s.ObtenerRutaBase(It.IsAny<long>()))
            .Throws(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(idCertificado);

        Assert.True(resultado.EsFallido);
    }
}
