using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Pruebas para <see cref="IncentivosPorAgenciaTablaVentasPeriodoCubSincronizacionHelper"/>.
/// </summary>
public class IncentivosPorAgenciaTablaVentasPeriodoCubSincronizacionHelperPruebasUnitarias
{
    [Fact]
    public void SincronizarVentasPeriodoDesdeCubPrecarga_DeberiaRellenarVentasYTotales()
    {
        var junio = new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var filas = new List<FilaTablaIncentivosPorAgenciaDto>
        {
            new()
            {
                Mes = "JUN - 2025",
                ReferenciaPrimerDiaMesCalendario = junio,
                VentasPeriodo = 0,
                MetaPeriodo = 10,
                EsFilaTotales = false
            },
            new()
            {
                Mes = "TOTALES",
                VentasPeriodo = 0,
                MetaPeriodo = 0,
                EsFilaTotales = true
            }
        };

        var cub = new List<VentasPrimeraCuotaCubPorMesLectura>
        {
            new(junio, new List<VentaConPrimeraCuotaCubPorRangoLectura>(), 8, 5)
        };

        IncentivosPorAgenciaTablaVentasPeriodoCubSincronizacionHelper.SincronizarVentasPeriodoDesdeMetricasMensuales(filas, cub);

        var mensual = filas.Single(f => !f.EsFilaTotales);
        Assert.Equal(8m, mensual.VentasPeriodo);
        Assert.Equal(5, mensual.NumeroEjecutivos);
        Assert.Contains("80", mensual.Cumplimiento, StringComparison.Ordinal);

        var totales = filas.Single(f => f.EsFilaTotales);
        Assert.Equal(8m, totales.VentasPeriodo);
    }

    [Fact]
    public void SincronizarVentasPeriodoDesdeCubPrecarga_SinCub_NoDeberiaLanzar()
    {
        var filas = new List<FilaTablaIncentivosPorAgenciaDto>
        {
            new() { Mes = "ENE - 2025", VentasPeriodo = 0, EsFilaTotales = false }
        };

        IncentivosPorAgenciaTablaVentasPeriodoCubSincronizacionHelper.SincronizarVentasPeriodoDesdeMetricasMensuales(filas, null);
        IncentivosPorAgenciaTablaVentasPeriodoCubSincronizacionHelper.SincronizarVentasPeriodoDesdeMetricasMensuales(filas, Array.Empty<VentasPrimeraCuotaCubPorMesLectura>());

        Assert.Equal(0m, filas[0].VentasPeriodo);
    }

    [Fact]
    public void SincronizarVentasPeriodoDesdeCubPrecarga_MetaEnPuntos_UsaPuntosCobradosParaCumplimiento()
    {
        var junio = new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var filas = new List<FilaTablaIncentivosPorAgenciaDto>
        {
            new()
            {
                Mes = "JUN - 2025",
                ReferenciaPrimerDiaMesCalendario = junio,
                VentasPeriodo = 0,
                MetaPeriodo = 105,
                MetaPeriodoEsMetaEnPuntos = true,
                PuntosCobradosPeriodo = 52m,
                EsFilaTotales = false
            }
        };

        var cub = new List<VentasPrimeraCuotaCubPorMesLectura>
        {
            new(junio, new List<VentaConPrimeraCuotaCubPorRangoLectura>(), 38, 5)
        };

        IncentivosPorAgenciaTablaVentasPeriodoCubSincronizacionHelper.SincronizarVentasPeriodoDesdeMetricasMensuales(filas, cub);

        var mensual = filas.Single(f => !f.EsFilaTotales);
        Assert.Equal(38m, mensual.VentasPeriodo);
        Assert.Equal("49,52%", mensual.Cumplimiento);
    }
}
