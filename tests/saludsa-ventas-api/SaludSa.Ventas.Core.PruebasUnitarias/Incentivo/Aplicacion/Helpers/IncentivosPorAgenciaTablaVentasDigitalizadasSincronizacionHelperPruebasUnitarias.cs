using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Pruebas para <see cref="IncentivosPorAgenciaTablaVentasDigitalizadasSincronizacionHelper"/>.
/// </summary>
public class IncentivosPorAgenciaTablaVentasDigitalizadasSincronizacionHelperPruebasUnitarias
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
    public void SincronizarVentasDigitalizadasPeriodoDesdePrecarga_DeberiaContarSoloIdsEnConjunto()
    {
        var idConDig = Guid.NewGuid();
        var idSinDig = Guid.NewGuid();
        var junio = new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var cub = new List<VentasPrimeraCuotaCubPorMesLectura>
        {
            new(
                junio,
                new List<VentaConPrimeraCuotaCubPorRangoLectura>
                {
                    Fila(idConDig, new DateTime(2025, 6, 15)),
                    Fila(idSinDig, new DateTime(2025, 6, 20))
                },
                2)
        };

        var filas = new List<FilaTablaIncentivosPorAgenciaDto>
        {
            new()
            {
                Mes = "JUN - 2025",
                ReferenciaPrimerDiaMesCalendario = junio,
                VentasPeriodo = 2,
                MetaPeriodo = 10,
                VentasDigitalizadasPeriodo = 0,
                EsFilaTotales = false
            },
            new() { Mes = "TOTALES", EsFilaTotales = true, VentasPeriodo = 2 }
        };

        var digitalizados = new HashSet<Guid> { idConDig };

        IncentivosPorAgenciaTablaVentasDigitalizadasSincronizacionHelper.SincronizarVentasDigitalizadasPeriodoDesdePrecarga(
            filas,
            cub,
            digitalizados);

        var mensual = filas.Single(f => !f.EsFilaTotales);
        Assert.Equal(1m, mensual.VentasDigitalizadasPeriodo);

        var totales = filas.Single(f => f.EsFilaTotales);
        Assert.Equal(1m, totales.VentasDigitalizadasPeriodo);
    }

    [Fact]
    public void SincronizarVentasDigitalizadasPeriodoDesdePrecarga_SinAgrupadas_NoDeberiaLanzar()
    {
        var filas = new List<FilaTablaIncentivosPorAgenciaDto>
        {
            new() { Mes = "ENE - 2025", VentasDigitalizadasPeriodo = 0, EsFilaTotales = false }
        };

        IncentivosPorAgenciaTablaVentasDigitalizadasSincronizacionHelper.SincronizarVentasDigitalizadasPeriodoDesdePrecarga(
            filas,
            null,
            new HashSet<Guid>());

        Assert.Equal(0m, filas[0].VentasDigitalizadasPeriodo);
    }
}
