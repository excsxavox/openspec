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
        Mock<IConsultarClientesListadoCasoDeUso>, Mock<IConsultarPagosInstalmentosCasoDeUso>,
        Mock<IConsultarSponsorsPorClienteCasoDeUso>, Mock<IObtenerFichaVentaClienteCasoDeUso>,
        Mock<IObtenerDetalleVentaFichaClienteCasoDeUso>, Mock<IConsultarContrapartesFichaCasoDeUso>) CrearMocks()
    {
        return (
            new Mock<IConsultarActividadRecienteCasoDeUso>(),
            new Mock<IConsultarDatosClientePorSponsorCasoDeUso>(),
            new Mock<IConsultarProductosClienteCasoDeUso>(),
            new Mock<IConsultarInfoClienteCasoDeUso>(),
            new Mock<IConsultarClientesListadoCasoDeUso>(),
            new Mock<IConsultarPagosInstalmentosCasoDeUso>(),
            new Mock<IConsultarSponsorsPorClienteCasoDeUso>(),
            new Mock<IObtenerFichaVentaClienteCasoDeUso>(),
            new Mock<IObtenerDetalleVentaFichaClienteCasoDeUso>(),
            new Mock<IConsultarContrapartesFichaCasoDeUso>());
    }

    [Fact]
    public void Constructor_ConConsultarActividadRecienteNull_DeberiaLanzarArgumentNullException()
    {
        var (_, m2, m3, m4, m5, m6, m7, m8, m9, m10) = CrearMocks();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasFichaClienteCasosDeUso(
                null!,
                m2.Object,
                m3.Object,
                m4.Object,
                m5.Object,
                m6.Object,
                m7.Object,
                m8.Object,
                m9.Object,
                m10.Object));
        Assert.Equal("consultarActividadReciente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarDatosClientePorSponsorNull_DeberiaLanzarArgumentNullException()
    {
        var (m1, _, m3, m4, m5, m6, m7, m8, m9, m10) = CrearMocks();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasFichaClienteCasosDeUso(
                m1.Object,
                null!,
                m3.Object,
                m4.Object,
                m5.Object,
                m6.Object,
                m7.Object,
                m8.Object,
                m9.Object,
                m10.Object));
        Assert.Equal("consultarDatosClientePorSponsor", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarProductosClienteNull_DeberiaLanzarArgumentNullException()
    {
        var (m1, m2, _, m4, m5, m6, m7, m8, m9, m10) = CrearMocks();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasFichaClienteCasosDeUso(
                m1.Object,
                m2.Object,
                null!,
                m4.Object,
                m5.Object,
                m6.Object,
                m7.Object,
                m8.Object,
                m9.Object,
                m10.Object));
        Assert.Equal("consultarProductosCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarInfoClienteNull_DeberiaLanzarArgumentNullException()
    {
        var (m1, m2, m3, _, m5, m6, m7, m8, m9, m10) = CrearMocks();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasFichaClienteCasosDeUso(
                m1.Object,
                m2.Object,
                m3.Object,
                null!,
                m5.Object,
                m6.Object,
                m7.Object,
                m8.Object,
                m9.Object,
                m10.Object));
        Assert.Equal("consultarInfoCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarClientesListadoNull_DeberiaLanzarArgumentNullException()
    {
        var (m1, m2, m3, m4, _, m6, m7, m8, m9, m10) = CrearMocks();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasFichaClienteCasosDeUso(
                m1.Object,
                m2.Object,
                m3.Object,
                m4.Object,
                null!,
                m6.Object,
                m7.Object,
                m8.Object,
                m9.Object,
                m10.Object));
        Assert.Equal("consultarClientesListado", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarPagosInstalmentosNull_DeberiaLanzarArgumentNullException()
    {
        var (m1, m2, m3, m4, m5, _, m7, m8, m9, m10) = CrearMocks();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasFichaClienteCasosDeUso(
                m1.Object,
                m2.Object,
                m3.Object,
                m4.Object,
                m5.Object,
                null!,
                m7.Object,
                m8.Object,
                m9.Object,
                m10.Object));
        Assert.Equal("consultarPagosInstalmentos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarSponsorsPorClienteNull_DeberiaLanzarArgumentNullException()
    {
        var (m1, m2, m3, m4, m5, m6, _, m8, m9, m10) = CrearMocks();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasFichaClienteCasosDeUso(
                m1.Object,
                m2.Object,
                m3.Object,
                m4.Object,
                m5.Object,
                m6.Object,
                null!,
                m8.Object,
                m9.Object,
                m10.Object));
        Assert.Equal("consultarSponsorsPorCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtenerFichaVentaClienteNull_DeberiaLanzarArgumentNullException()
    {
        var (m1, m2, m3, m4, m5, m6, m7, _, m9, m10) = CrearMocks();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasFichaClienteCasosDeUso(
                m1.Object,
                m2.Object,
                m3.Object,
                m4.Object,
                m5.Object,
                m6.Object,
                m7.Object,
                null!,
                m9.Object,
                m10.Object));
        Assert.Equal("obtenerFichaVentaCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtenerDetalleVentaFichaClienteNull_DeberiaLanzarArgumentNullException()
    {
        var (m1, m2, m3, m4, m5, m6, m7, m8, _, m10) = CrearMocks();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasFichaClienteCasosDeUso(
                m1.Object,
                m2.Object,
                m3.Object,
                m4.Object,
                m5.Object,
                m6.Object,
                m7.Object,
                m8.Object,
                null!,
                m10.Object));
        Assert.Equal("obtenerDetalleVentaFichaCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarContrapartesFichaNull_DeberiaLanzarArgumentNullException()
    {
        var (m1, m2, m3, m4, m5, m6, m7, m8, m9, _) = CrearMocks();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasFichaClienteCasosDeUso(
                m1.Object,
                m2.Object,
                m3.Object,
                m4.Object,
                m5.Object,
                m6.Object,
                m7.Object,
                m8.Object,
                m9.Object,
                null!));
        Assert.Equal("consultarContrapartesFicha", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConTodosLosCasosDeUso_DeberiaExponerPropiedadesCorrectamente()
    {
        var (m1, m2, m3, m4, m5, m6, m7, m8, m9, m10) = CrearMocks();
        var dependencias = new DependenciasFichaClienteCasosDeUso(
            m1.Object,
            m2.Object,
            m3.Object,
            m4.Object,
            m5.Object,
            m6.Object,
            m7.Object,
            m8.Object,
            m9.Object,
            m10.Object);

        Assert.Same(m1.Object, dependencias.ConsultarActividadReciente);
        Assert.Same(m2.Object, dependencias.ConsultarDatosClientePorSponsor);
        Assert.Same(m3.Object, dependencias.ConsultarProductosCliente);
        Assert.Same(m4.Object, dependencias.ConsultarInfoCliente);
        Assert.Same(m5.Object, dependencias.ConsultarClientesListado);
        Assert.Same(m6.Object, dependencias.ConsultarPagosInstalmentos);
        Assert.Same(m7.Object, dependencias.ConsultarSponsorsPorCliente);
        Assert.Same(m8.Object, dependencias.ObtenerFichaVentaCliente);
        Assert.Same(m9.Object, dependencias.ObtenerDetalleVentaFichaCliente);
        Assert.Same(m10.Object, dependencias.ConsultarContrapartesFicha);
    }
}
