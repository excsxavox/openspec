using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios.Dependencias;

/// <summary>
/// Pruebas unitarias para <see cref="DependenciasServiciosEnriquecimientoCertificado"/>.
/// </summary>
public class DependenciasServiciosEnriquecimientoCertificadoPruebasUnitarias
{
    private readonly Mock<IObtencionDatosAgenciaAsesorServicio> _mockObtencionDatosAgenciaAsesor;
    private readonly Mock<IObtencionDatosCatalogoCertificadoServicio> _mockObtencionDatosCatalogo;
    private readonly Mock<IObtencionDatosIntervinientesServicio> _mockObtencionDatosIntervinientes;

    public DependenciasServiciosEnriquecimientoCertificadoPruebasUnitarias()
    {
        _mockObtencionDatosAgenciaAsesor = new Mock<IObtencionDatosAgenciaAsesorServicio>();
        _mockObtencionDatosCatalogo = new Mock<IObtencionDatosCatalogoCertificadoServicio>();
        _mockObtencionDatosIntervinientes = new Mock<IObtencionDatosIntervinientesServicio>();
    }

    private static DependenciasServiciosEnriquecimientoCertificado CrearSut(
        IObtencionDatosAgenciaAsesorServicio obtencionDatosAgenciaAsesor,
        IObtencionDatosCatalogoCertificadoServicio obtencionDatosCatalogo,
        IObtencionDatosIntervinientesServicio obtencionDatosIntervinientes)
    {
        return new DependenciasServiciosEnriquecimientoCertificado(
            obtencionDatosAgenciaAsesor,
            obtencionDatosCatalogo,
            obtencionDatosIntervinientes);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseYExponerPropiedades()
    {
        var sut = CrearSut(
            _mockObtencionDatosAgenciaAsesor.Object,
            _mockObtencionDatosCatalogo.Object,
            _mockObtencionDatosIntervinientes.Object);

        Assert.NotNull(sut.ObtencionDatosAgenciaAsesor);
        Assert.NotNull(sut.ObtencionDatosCatalogo);
        Assert.NotNull(sut.ObtencionDatosIntervinientes);
        Assert.Same(_mockObtencionDatosAgenciaAsesor.Object, sut.ObtencionDatosAgenciaAsesor);
        Assert.Same(_mockObtencionDatosCatalogo.Object, sut.ObtencionDatosCatalogo);
        Assert.Same(_mockObtencionDatosIntervinientes.Object, sut.ObtencionDatosIntervinientes);
    }

    [Fact]
    public void Constructor_ConObtencionDatosAgenciaAsesorNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearSut(
                null!,
                _mockObtencionDatosCatalogo.Object,
                _mockObtencionDatosIntervinientes.Object));
        Assert.Equal("obtencionDatosAgenciaAsesor", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtencionDatosCatalogoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearSut(
                _mockObtencionDatosAgenciaAsesor.Object,
                null!,
                _mockObtencionDatosIntervinientes.Object));
        Assert.Equal("obtencionDatosCatalogo", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtencionDatosIntervinientesNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearSut(
                _mockObtencionDatosAgenciaAsesor.Object,
                _mockObtencionDatosCatalogo.Object,
                null!));
        Assert.Equal("obtencionDatosIntervinientes", ex.ParamName);
    }
}
