using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Pruebas para <see cref="IncentivosPorAgenciaTablaMetaPresupuestoHunterHelper"/>.
/// </summary>
public class IncentivosPorAgenciaTablaMetaPresupuestoHunterHelperPruebasUnitarias
{
    [Fact]
    public void AplicarMetaPresupuesto_MetaVentasPorEjecutivoDosFilasYSumaPorNumeroEjecutivos()
    {
        var enero2025 = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var filas = new List<FilaTablaIncentivosPorAgenciaDto>
        {
            new()
            {
                Mes = "ENE - 2025",
                ReferenciaPrimerDiaMesCalendario = enero2025,
                NumeroEjecutivos = 2,
                VentasPeriodo = 5,
                MetaPeriodo = 0,
                EsFilaTotales = false
            }
        };

        var parametros = new List<ParametroIncentivoDto>
        {
            new()
            {
                Parametro = IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaVentasPorEjecutivo,
                Valor = "3",
                VigenciaDesde = new DateOnly(2025, 1, 1),
                VigenciaHasta = new DateOnly(2025, 1, 31)
            },
            new()
            {
                Parametro = IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaVentasPorEjecutivo,
                Valor = "7",
                VigenciaDesde = new DateOnly(2025, 1, 1),
                VigenciaHasta = null
            }
        };

        IncentivosPorAgenciaTablaMetaPresupuestoHunterHelper.AplicarMetaPresupuestoPorMesRecalcularCumplimientoYTotales(
            filas,
            parametros);

        var datos = filas.Where(f => !f.EsFilaTotales).ToList();
        Assert.Single(datos);
        Assert.False(datos[0].MetaPeriodoEsMetaEnPuntos);
        Assert.Equal(20m, datos[0].MetaPeriodo);
        Assert.Equal("25,00%", datos[0].Cumplimiento);

        var total = filas.First(f => f.EsFilaTotales);
        Assert.Equal(20m, total.MetaPeriodo);
        Assert.Equal(2, total.NumeroEjecutivos);
        Assert.False(total.MetaPeriodoEsMetaEnPuntos);
        Assert.Equal("25,00%", total.Cumplimiento);
    }

    [Fact]
    public void AplicarMetaPresupuesto_PriorizaMetaPuntosGerenteNivel1SobreMetaVentasPorEjecutivo()
    {
        var marzo2025 = new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var filas = new List<FilaTablaIncentivosPorAgenciaDto>
        {
            new()
            {
                Mes = "MAR - 2025",
                ReferenciaPrimerDiaMesCalendario = marzo2025,
                NumeroEjecutivos = 4,
                VentasPeriodo = 1,
                EsFilaTotales = false
            }
        };

        var parametros = new List<ParametroIncentivoDto>
        {
            new()
            {
                Parametro = IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaVentasPorEjecutivo,
                Valor = "99",
                VigenciaDesde = new DateOnly(2025, 3, 1),
                VigenciaHasta = null
            },
            new()
            {
                Parametro = IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaPuntosGerenteNivel1,
                Valor = "2",
                VigenciaDesde = new DateOnly(2025, 3, 1),
                VigenciaHasta = null
            }
        };

        IncentivosPorAgenciaTablaMetaPresupuestoHunterHelper.AplicarMetaPresupuestoPorMesRecalcularCumplimientoYTotales(
            filas,
            parametros);

        var mensual = filas.First(f => !f.EsFilaTotales);
        Assert.Equal(8m, mensual.MetaPeriodo);
        Assert.False(mensual.MetaPeriodoEsMetaEnPuntos);
        Assert.Equal("12,50%", mensual.Cumplimiento);
    }

    [Fact]
    public void AplicarMetaPresupuesto_FueraDeVigenciaDelMes_NoSumaValor()
    {
        var febrero2025 = new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var filas = new List<FilaTablaIncentivosPorAgenciaDto>
        {
            new()
            {
                Mes = "FEB - 2025",
                ReferenciaPrimerDiaMesCalendario = febrero2025,
                NumeroEjecutivos = 3,
                VentasPeriodo = 0,
                EsFilaTotales = false
            }
        };

        var parametros = new List<ParametroIncentivoDto>
        {
            new()
            {
                Parametro = IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaVentasPorEjecutivo,
                Valor = "10",
                VigenciaDesde = new DateOnly(2025, 1, 1),
                VigenciaHasta = new DateOnly(2025, 1, 31)
            }
        };

        IncentivosPorAgenciaTablaMetaPresupuestoHunterHelper.AplicarMetaPresupuestoPorMesRecalcularCumplimientoYTotales(
            filas,
            parametros);

        Assert.Equal(0m, filas.First(f => !f.EsFilaTotales).MetaPeriodo);
    }
}
