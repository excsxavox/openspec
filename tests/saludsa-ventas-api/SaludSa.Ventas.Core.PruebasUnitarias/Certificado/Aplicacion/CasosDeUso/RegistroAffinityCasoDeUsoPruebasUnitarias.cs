using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para RegistroAffinityCasoDeUso.
/// Caso de uso complejo con muchas dependencias externas (gRPC, servicios).
/// </summary>
public class RegistroAffinityCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IDependenciasRegistroAffinity> _mockDependencias;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly RegistroAffinityCasoDeUso _casoDeUso;

    public RegistroAffinityCasoDeUsoPruebasUnitarias()
    {
        _mockDependencias = new Mock<IDependenciasRegistroAffinity>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new RegistroAffinityCasoDeUso(
            _mockDependencias.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConDependenciasNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new RegistroAffinityCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("dependencias", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new RegistroAffinityCasoDeUso(_mockDependencias.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }
}
