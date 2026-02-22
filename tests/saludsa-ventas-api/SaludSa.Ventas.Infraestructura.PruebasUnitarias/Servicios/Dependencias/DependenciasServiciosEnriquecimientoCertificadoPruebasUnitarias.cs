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

    private DependenciasServiciosEnriquecimientoCertificado CrearDependencias()
    {
        return new DependenciasServiciosEnriquecimientoCertificado(
            _mockObtencionDatosAgenciaAsesor.Object,
            _mockObtencionDatosCatalogo.Object,
            _mockObtencionDatosIntervinientes.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConObtencionDatosAgenciaAsesorNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasServiciosEnriquecimientoCertificado(
                null!,
                _mockObtencionDatosCatalogo.Object,
                _mockObtencionDatosIntervinientes.Object));
        Assert.Equal("obtencionDatosAgenciaAsesor", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtencionDatosCatalogoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasServiciosEnriquecimientoCertificado(
                _mockObtencionDatosAgenciaAsesor.Object,
                null!,
                _mockObtencionDatosIntervinientes.Object));
        Assert.Equal("obtencionDatosCatalogo", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtencionDatosIntervinientesNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasServiciosEnriquecimientoCertificado(
                _mockObtencionDatosAgenciaAsesor.Object,
                _mockObtencionDatosCatalogo.Object,
                null!));
        Assert.Equal("obtencionDatosIntervinientes", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConTodosLosParametrosValidos_DeberiaInicializarPropiedades()
    {
        var dependencias = CrearDependencias();

        Assert.NotNull(dependencias.ObtencionDatosAgenciaAsesor);
        Assert.NotNull(dependencias.ObtencionDatosCatalogo);
        Assert.NotNull(dependencias.ObtencionDatosIntervinientes);
        Assert.Equal(_mockObtencionDatosAgenciaAsesor.Object, dependencias.ObtencionDatosAgenciaAsesor);
        Assert.Equal(_mockObtencionDatosCatalogo.Object, dependencias.ObtencionDatosCatalogo);
        Assert.Equal(_mockObtencionDatosIntervinientes.Object, dependencias.ObtencionDatosIntervinientes);
    }

    #endregion
}
