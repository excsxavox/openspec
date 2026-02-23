using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Contratos;

/// <summary>
/// Pruebas unitarias para el record <see cref="DatosRegistroPlanCertificado"/>.
/// </summary>
public class DatosRegistroPlanCertificadoPruebasUnitarias
{
    [Fact]
    public void Crear_ConTodosLosParametros_DeberiaReflejarValores()
    {
        var datos = new DatosRegistroPlanCertificado(
            NumeroCertificado: "CERT-001",
            IdContratoAffinity: 12345L,
            NombrePlan: "Plan Básico",
            IsContentCovered: true,
            IsStructureCovered: false,
            HtmlCoberturas: "<table>...</table>");

        Assert.Equal("CERT-001", datos.NumeroCertificado);
        Assert.Equal(12345L, datos.IdContratoAffinity);
        Assert.Equal("Plan Básico", datos.NombrePlan);
        Assert.True(datos.IsContentCovered);
        Assert.False(datos.IsStructureCovered);
        Assert.Equal("<table>...</table>", datos.HtmlCoberturas);
    }

    [Fact]
    public void Crear_SinHtmlCoberturas_DeberiaUsarValorPorDefectoNull()
    {
        var datos = new DatosRegistroPlanCertificado(
            NumeroCertificado: null,
            IdContratoAffinity: null,
            NombrePlan: "Plan",
            IsContentCovered: null,
            IsStructureCovered: null);

        Assert.Null(datos.HtmlCoberturas);
        Assert.Null(datos.NumeroCertificado);
        Assert.Null(datos.IdContratoAffinity);
        Assert.Equal("Plan", datos.NombrePlan);
    }
}
