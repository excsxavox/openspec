using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Pruebas para <see cref="VentasPrimeraCuotaCubPorZonaPeriodoHelper"/>.
/// </summary>
public class VentasPrimeraCuotaCubPorZonaPeriodoHelperPruebasUnitarias
{
    private static VentaConPrimeraCuotaCubPorRangoLectura Fila(Guid idLugar) =>
        new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            idLugar,
            1L,
            new DateTime(2026, 1, 10),
            1,
            0,
            Guid.NewGuid(),
            "estado",
            null,
            1,
            null,
            null,
            0);

    [Fact]
    public void FiltrarFilasCubPorCriteriosZona_SinCriteriosRestrictivos_DeberiaConservarTodas()
    {
        var idLugar = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var filas = new List<VentaConPrimeraCuotaCubPorRangoLectura> { Fila(idLugar) };
        var lugarZona = new Dictionary<Guid, Guid> { { idLugar, idZona } };
        var zonas = new Dictionary<Guid, (string? Nombre, string? RutaJerarquia)>
        {
            { idZona, ("Norte", "País > Norte > Quito") }
        };

        var r = VentasPrimeraCuotaCubPorZonaPeriodoHelper.FiltrarFilasCubPorCriteriosZona(
            filas,
            lugarZona,
            zonas,
            new List<string>());

        Assert.Single(r);
    }

    [Fact]
    public void FiltrarFilasCubPorCriteriosZona_ConZona_DeberiaFiltrar()
    {
        var idLugarOk = Guid.NewGuid();
        var idLugarNo = Guid.NewGuid();
        var zOk = Guid.NewGuid();
        var zNo = Guid.NewGuid();
        var filas = new List<VentaConPrimeraCuotaCubPorRangoLectura> { Fila(idLugarOk), Fila(idLugarNo) };
        var lugarZona = new Dictionary<Guid, Guid>
        {
            { idLugarOk, zOk },
            { idLugarNo, zNo }
        };
        var zonas = new Dictionary<Guid, (string? Nombre, string? RutaJerarquia)>
        {
            { zOk, (null, "Región A > Zona X") },
            { zNo, (null, "Región B > Zona Y") }
        };

        var r = VentasPrimeraCuotaCubPorZonaPeriodoHelper.FiltrarFilasCubPorCriteriosZona(
            filas,
            lugarZona,
            zonas,
            new List<string> { "Zona X" });

        Assert.Single(r);
        Assert.Equal(idLugarOk, r[0].IdLugar);
    }

    [Fact]
    public void CalcularDistribucionConteoPorZona_DosLugaresMismaZona_DeberiaSumar()
    {
        var idL1 = Guid.NewGuid();
        var idL2 = Guid.NewGuid();
        var idZ = Guid.NewGuid();
        var filas = new List<VentaConPrimeraCuotaCubPorRangoLectura> { Fila(idL1), Fila(idL2) };
        var lugarZona = new Dictionary<Guid, Guid> { { idL1, idZ }, { idL2, idZ } };
        var zonas = new Dictionary<Guid, (string? Nombre, string? RutaJerarquia)>
        {
            { idZ, ("Zeta", null) }
        };

        var r = VentasPrimeraCuotaCubPorZonaPeriodoHelper.CalcularDistribucionConteoPorZona(filas, lugarZona, zonas);

        Assert.Single(r);
        Assert.Equal(idZ, r[0].IdZona);
        Assert.Equal(2, r[0].Cantidad);
        Assert.Equal("Zeta", r[0].NombreZona);
    }
}
