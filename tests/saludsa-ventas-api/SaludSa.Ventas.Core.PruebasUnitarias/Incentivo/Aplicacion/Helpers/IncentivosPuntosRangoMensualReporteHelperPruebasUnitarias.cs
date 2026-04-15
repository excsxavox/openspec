using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Pruebas para <see cref="IncentivosPuntosRangoMensualReporteHelper"/>.
/// </summary>
public sealed class IncentivosPuntosRangoMensualReporteHelperPruebasUnitarias
{
    [Fact]
    public void ObtenerTramosPorMesCalendario_EneAMar2025Utc_TresMesesSinAnioPrevio()
    {
        var inicio = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var fin = new DateTime(2025, 3, 31, 23, 59, 59, DateTimeKind.Utc);

        var tramos = IncentivosPuntosRangoMensualReporteHelper.ObtenerTramosPorMesCalendario(inicio, fin);

        Assert.Equal(3, tramos.Count);
        Assert.All(tramos, t => Assert.Equal(DateTimeKind.Utc, t.Inicio.Kind));
        Assert.All(tramos, t => Assert.Equal(DateTimeKind.Utc, t.Fin.Kind));
        Assert.DoesNotContain(tramos, t => t.Inicio.Year < 2025);
        Assert.Equal((2025, 1), (tramos[0].Inicio.Year, tramos[0].Inicio.Month));
        Assert.Equal((2025, 3), (tramos[2].Inicio.Year, tramos[2].Inicio.Month));
    }
}
