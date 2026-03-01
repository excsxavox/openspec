using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;
using Xunit;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios.Dependencias;

/// <summary>
/// Pruebas unitarias para <see cref="DependenciasFichaClienteCasosDeUso"/>.
/// </summary>
public class DependenciasFichaClienteCasosDeUsoPruebasUnitarias
{
    private static (Mock<IConsultarActividadRecienteCasoDeUso>, Mock<IConsultarDatosClientePorSponsorCasoDeUso>,
        Mock<IConsultarProductosClienteCasoDeUso>, Mock<IConsultarInfoClienteCasoDeUso>,
        Mock<IConsultarClientesListadoCasoDeUso>, Mock<IConsultarPagosInstalmentosCasoDeUso>) CrearMocks()
    {
        return (
            new Mock<IConsultarActividadRecienteCasoDeUso>(),
            new Mock<IConsultarDatosClientePorSponsorCasoDeUso>(),
            new Mock<IConsultarProductosClienteCasoDeUso>(),
            new Mock<IConsultarInfoClienteCasoDeUso>(),
            new Mock<IConsultarClientesListadoCasoDeUso>(),
            new Mock<IConsultarPagosInstalmentosCasoDeUso>());
    }

    [Fact]
    public void Constructor_ConConsultarActividadRecienteNull_DeberiaLanzarArgumentNullException()
    {
        var (_, m2, m3, m4, m5, m6) = CrearMocks();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasFichaClienteCasosDeUso(
                null!,
                m2.Object,
                m3.Object,
                m4.Object,
                m5.Object,
                m6.Object));
        Assert.Equal("consultarActividadReciente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarDatosClientePorSponsorNull_DeberiaLanzarArgumentNullException()
    {
        var (m1, _, m3, m4, m5, m6) = CrearMocks();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasFichaClienteCasosDeUso(
                m1.Object,
                null!,
                m3.Object,
                m4.Object,
                m5.Object,
                m6.Object));
        Assert.Equal("consultarDatosClientePorSponsor", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarProductosClienteNull_DeberiaLanzarArgumentNullException()
    {
        var (m1, m2, _, m4, m5, m6) = CrearMocks();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasFichaClienteCasosDeUso(
                m1.Object,
                m2.Object,
                null!,
                m4.Object,
                m5.Object,
                m6.Object));
        Assert.Equal("consultarProductosCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarInfoClienteNull_DeberiaLanzarArgumentNullException()
    {
        var (m1, m2, m3, _, m5, m6) = CrearMocks();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasFichaClienteCasosDeUso(
                m1.Object,
                m2.Object,
                m3.Object,
                null!,
                m5.Object,
                m6.Object));
        Assert.Equal("consultarInfoCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarClientesListadoNull_DeberiaLanzarArgumentNullException()
    {
        var (m1, m2, m3, m4, _, m6) = CrearMocks();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasFichaClienteCasosDeUso(
                m1.Object,
                m2.Object,
                m3.Object,
                m4.Object,
                null!,
                m6.Object));
        Assert.Equal("consultarClientesListado", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarPagosInstalmentosNull_DeberiaLanzarArgumentNullException()
    {
        var (m1, m2, m3, m4, m5, _) = CrearMocks();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasFichaClienteCasosDeUso(
                m1.Object,
                m2.Object,
                m3.Object,
                m4.Object,
                m5.Object,
                null!));
        Assert.Equal("consultarPagosInstalmentos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConTodosLosCasosDeUso_DeberiaExponerPropiedadesCorrectamente()
    {
        var (m1, m2, m3, m4, m5, m6) = CrearMocks();
        var dependencias = new DependenciasFichaClienteCasosDeUso(
            m1.Object,
            m2.Object,
            m3.Object,
            m4.Object,
            m5.Object,
            m6.Object);

        Assert.Same(m1.Object, dependencias.ConsultarActividadReciente);
        Assert.Same(m2.Object, dependencias.ConsultarDatosClientePorSponsor);
        Assert.Same(m3.Object, dependencias.ConsultarProductosCliente);
        Assert.Same(m4.Object, dependencias.ConsultarInfoCliente);
        Assert.Same(m5.Object, dependencias.ConsultarClientesListado);
        Assert.Same(m6.Object, dependencias.ConsultarPagosInstalmentos);
    }
}
