using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper"/>.
/// </summary>
public class VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelperPruebasUnitarias
{
    private static VentaConPrimeraCuotaCubPorRangoLectura Fila(Guid idVentas, DateTime? fechaVenta) =>
        new(
            idVentas,
            Guid.NewGuid(),
            Guid.NewGuid(),
            1L,
            fechaVenta,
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
    public void AgruparPorMesCalendarioFechaVenta_Vacio_DeberiaRetornarListaVacia()
    {
        var r = VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper.AgruparPorMesCalendarioFechaVenta(
            Array.Empty<VentaConPrimeraCuotaCubPorRangoLectura>());
        Assert.Empty(r);
    }

    [Fact]
    public void AgruparPorMesCalendarioFechaVenta_DosMeses_DeberiaCantidadYOrden()
    {
        var filas = new List<VentaConPrimeraCuotaCubPorRangoLectura>
        {
            Fila(Guid.NewGuid(), new DateTime(2026, 2, 15)),
            Fila(Guid.NewGuid(), new DateTime(2026, 1, 10)),
            Fila(Guid.NewGuid(), new DateTime(2026, 1, 20))
        };

        var r = VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper.AgruparPorMesCalendarioFechaVenta(filas);

        Assert.Equal(2, r.Count);
        Assert.Equal(new DateTime(2026, 1, 1), r[0].PrimerDiaMesCalendario);
        Assert.Equal(2, r[0].Cantidad);
        Assert.Equal(2, r[0].Filas.Count);
        Assert.Equal(new DateTime(2026, 2, 1), r[1].PrimerDiaMesCalendario);
        Assert.Equal(1, r[1].Cantidad);
    }

    [Fact]
    public void AgruparPorMesCalendarioFechaVentaCompletandoRango_DeberiaIncluirMesSinFilas()
    {
        var filas = new List<VentaConPrimeraCuotaCubPorRangoLectura>
        {
            Fila(Guid.NewGuid(), new DateTime(2026, 1, 5))
        };

        var r = VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper.AgruparPorMesCalendarioFechaVentaCompletandoRango(
            filas,
            new DateTime(2026, 1, 1),
            new DateTime(2026, 3, 31));

        Assert.Equal(3, r.Count);
        Assert.Equal(1, r[0].Cantidad);
        Assert.Equal(0, r[1].Cantidad);
        Assert.Empty(r[1].Filas);
        Assert.Equal(0, r[2].Cantidad);
    }

    [Fact]
    public void AgruparPorMesCalendarioFechaVentaCompletandoRango_InicioMayorFin_DeberiaVacio()
    {
        var r = VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper.AgruparPorMesCalendarioFechaVentaCompletandoRango(
            Array.Empty<VentaConPrimeraCuotaCubPorRangoLectura>(),
            new DateTime(2026, 5, 1),
            new DateTime(2026, 1, 1));
        Assert.Empty(r);
    }

    [Fact]
    public void CompletarRangoMesesVacios_DesdeGruposPreexistentes_DeberiaCoincidirConCompletandoRango()
    {
        var filas = new List<VentaConPrimeraCuotaCubPorRangoLectura>
        {
            Fila(Guid.NewGuid(), new DateTime(2026, 1, 5))
        };

        var esperado = VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper.AgruparPorMesCalendarioFechaVentaCompletandoRango(
            filas,
            new DateTime(2026, 1, 1),
            new DateTime(2026, 3, 31));

        var preAgrupado = VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper.AgruparPorMesCalendarioFechaVenta(filas);
        var actual = VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper.CompletarRangoMesesVacios(
            preAgrupado,
            new DateTime(2026, 1, 1),
            new DateTime(2026, 3, 31));

        Assert.Equal(esperado.Count, actual.Count);
        for (var i = 0; i < esperado.Count; i++)
        {
            Assert.Equal(esperado[i].PrimerDiaMesCalendario, actual[i].PrimerDiaMesCalendario);
            Assert.Equal(esperado[i].Cantidad, actual[i].Cantidad);
        }
    }

    [Fact]
    public void ObtenerFilasParaPrimerDiaMesCalendario_NullAgrupadas_DeberiaLanzarArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper.ObtenerFilasParaPrimerDiaMesCalendario(
                null!,
                new DateTime(2026, 2, 10)));
    }

    [Fact]
    public void ObtenerFilasParaPrimerDiaMesCalendario_CoincideMes_DeberiaRetornarFilasDeEseMes()
    {
        var idV1 = Guid.NewGuid();
        var agrupadas = new List<VentasPrimeraCuotaCubPorMesLectura>
        {
            new(new DateTime(2026, 1, 1), new List<VentaConPrimeraCuotaCubPorRangoLectura> { Fila(idV1, new DateTime(2026, 1, 5)) }, 1),
            new(new DateTime(2026, 2, 1), new List<VentaConPrimeraCuotaCubPorRangoLectura>(), 0)
        };

        var filas = VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper.ObtenerFilasParaPrimerDiaMesCalendario(
            agrupadas,
            new DateTime(2026, 1, 20));

        Assert.Single(filas);
        Assert.Equal(idV1, filas[0].IdVentas);
    }

    [Fact]
    public void ObtenerFilasParaPrimerDiaMesCalendario_SinMes_DeberiaListaVacia()
    {
        var agrupadas = new List<VentasPrimeraCuotaCubPorMesLectura>
        {
            new(new DateTime(2026, 1, 1), new List<VentaConPrimeraCuotaCubPorRangoLectura>(), 0)
        };

        var filas = VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper.ObtenerFilasParaPrimerDiaMesCalendario(
            agrupadas,
            new DateTime(2026, 3, 1));

        Assert.Empty(filas);
    }
}
