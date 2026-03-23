using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="DetalleEstructuraHelper"/>.
/// </summary>
public class DetalleEstructuraHelperPruebasUnitarias
{
    #region FormatearComoTextoLegibleParaFicha

    [Fact]
    public void FormatearComoTextoLegibleParaFicha_ConNull_DeberiaRetornarNull()
    {
        Assert.Null(DetalleEstructuraHelper.FormatearComoTextoLegibleParaFicha(null));
    }

    [Fact]
    public void FormatearComoTextoLegibleParaFicha_ConArrayVacioJson_DeberiaRetornarNull()
    {
        Assert.Null(DetalleEstructuraHelper.FormatearComoTextoLegibleParaFicha("[]"));
    }

    [Fact]
    public void FormatearComoTextoLegibleParaFicha_ConJsonValido_DeberiaListarPartesYMateriales()
    {
        var items = new List<DetalleEstructuraItemDto>
        {
            new("Estructura", true, false, false, false, false),
            new("Paredes", false, false, true, true, false),
        };
        var json = DetalleEstructuraHelper.Serializar(items);
        var texto = DetalleEstructuraHelper.FormatearComoTextoLegibleParaFicha(json);
        Assert.NotNull(texto);
        Assert.Contains("Estructura: Hormigón", texto, StringComparison.Ordinal);
        Assert.Contains("Paredes: Madera, Ladrillo/Bloque", texto, StringComparison.Ordinal);
        Assert.Contains(Environment.NewLine, texto, StringComparison.Ordinal);
    }

    [Fact]
    public void FormatearComoTextoLegibleParaFicha_ConTextoPlano_DeberiaDevolverElMismoTexto()
    {
        const string plano = "Ladrillo visto";
        Assert.Equal(plano, DetalleEstructuraHelper.FormatearComoTextoLegibleParaFicha(plano));
    }

    #endregion
}
