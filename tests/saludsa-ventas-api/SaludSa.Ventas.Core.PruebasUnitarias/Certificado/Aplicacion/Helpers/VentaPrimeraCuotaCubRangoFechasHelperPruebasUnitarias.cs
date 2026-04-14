using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="VentaPrimeraCuotaCubRangoFechasHelper"/>.
/// </summary>
public class VentaPrimeraCuotaCubRangoFechasHelperPruebasUnitarias
{
    [Fact]
    public void NormalizarRangoPorFechaVentaInclusive_UnDia_DeberiaFinExclusivoDiaSiguiente()
    {
        var desde = new DateTime(2026, 3, 10, 15, 30, 0, DateTimeKind.Unspecified);
        var hasta = new DateTime(2026, 3, 10, 8, 0, 0, DateTimeKind.Unspecified);

        var (inicio, finExclusivo) = VentaPrimeraCuotaCubRangoFechasHelper.NormalizarRangoPorFechaVentaInclusive(desde, hasta);

        Assert.Equal(new DateTime(2026, 3, 10), inicio);
        Assert.Equal(new DateTime(2026, 3, 11), finExclusivo);
    }

    [Fact]
    public void NormalizarRangoPorFechaVentaInclusive_VariosDias_DeberiaCubrirRangoInclusive()
    {
        var desde = new DateTime(2026, 1, 1);
        var hasta = new DateTime(2026, 1, 31);

        var (inicio, finExclusivo) = VentaPrimeraCuotaCubRangoFechasHelper.NormalizarRangoPorFechaVentaInclusive(desde, hasta);

        Assert.Equal(new DateTime(2026, 1, 1), inicio);
        Assert.Equal(new DateTime(2026, 2, 1), finExclusivo);
    }

    [Fact]
    public void ObtenerUltimoDiaMesCalendarioInclusive_Enero_DeberiaSer31()
    {
        var ultimo = VentaPrimeraCuotaCubRangoFechasHelper.ObtenerUltimoDiaMesCalendarioInclusive(new DateTime(2026, 1, 5));
        Assert.Equal(new DateTime(2026, 1, 31), ultimo);
    }

    [Fact]
    public void ObtenerUltimoDiaMesCalendarioInclusive_FebreroBisiesto_DeberiaSer29()
    {
        var ultimo = VentaPrimeraCuotaCubRangoFechasHelper.ObtenerUltimoDiaMesCalendarioInclusive(new DateTime(2024, 2, 1));
        Assert.Equal(new DateTime(2024, 2, 29), ultimo);
    }
}
