using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios.Dependencias;

/// <summary>
/// Pruebas unitarias para <see cref="DependenciasConsultaDigitalizacionControlador"/>.
/// </summary>
public class DependenciasConsultaDigitalizacionControladorPruebasUnitarias
{
    [Fact]
    public void Constructor_ConConsultarDigitalizacionNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasConsultaDigitalizacionControlador(
                null!,
                new Mock<IObtenerNombreArchivoPorIdVentaCasoDeUso>().Object,
                new Mock<IObtenerIdContratoAffinityPorIdVentaCasoDeUso>().Object));

        Assert.Equal("consultarDigitalizacionCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaExponerPropiedades()
    {
        var mockConsultar = new Mock<IConsultarDigitalizacionCasoDeUso>();
        var mockNombre = new Mock<IObtenerNombreArchivoPorIdVentaCasoDeUso>();
        var mockContrato = new Mock<IObtenerIdContratoAffinityPorIdVentaCasoDeUso>();

        var d = new DependenciasConsultaDigitalizacionControlador(
            mockConsultar.Object,
            mockNombre.Object,
            mockContrato.Object);

        Assert.Same(mockConsultar.Object, d.ConsultarDigitalizacionCasoDeUso);
        Assert.Same(mockNombre.Object, d.ObtenerNombreArchivoPorIdVentaCasoDeUso);
        Assert.Same(mockContrato.Object, d.ObtenerIdContratoAffinityPorIdVentaCasoDeUso);
    }
}
