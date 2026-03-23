using System.Globalization;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.Helpers;

/// <summary>
/// Pruebas para <see cref="DetallePagosTotalesPresentacionHelper"/>.
/// </summary>
public class DetallePagosTotalesPresentacionHelperPruebasUnitarias
{
    private static readonly CultureInfo CulturaEsEc = CultureInfo.GetCultureInfo("es-EC");

    [Fact]
    public void MapearAgregadosAPresentacion_ConAgregadosValidos_DeberiaProducirCadenasEsEc()
    {
        var agregados = new ReporteDetallePagosTotalesAgregadosDto
        {
            TotalRegistros = 144_032,
            TotalCobrosPeriodoCantidad = 144_032,
            TotalCobrosPeriodoValor = 2_167_251.43m,
            TotalCobrosCuentasCantidad = 76_714,
            TotalCobrosCuentasValor = 1_181_757.43m,
            TotalCobrosTarjetasCantidad = 67_318,
            TotalCobrosTarjetasValor = 985_494.00m,
            TotalImpuestosCantidad = 67_318,
            TotalImpuestosValor = 19_709.88m,
            PrimaTotalTarjetasValor = 965_784.12m,
            TotalDevolucionesCantidad = 0,
            TotalDevolucionesValor = 0m
        };

        var presentacion = DetallePagosTotalesPresentacionHelper.MapearAgregadosAPresentacion(agregados);

        Assert.Equal(144_032.ToString("N0", CulturaEsEc), presentacion.TotalRegistros);
        Assert.Equal(2_167_251.43m.ToString("N2", CulturaEsEc), presentacion.TotalCobrosPeriodoValor);
        Assert.Equal(0.ToString("N0", CulturaEsEc), presentacion.TotalDevolucionesCantidad);
        Assert.Equal(0m.ToString("N2", CulturaEsEc), presentacion.TotalDevolucionesValor);
    }

    [Fact]
    public void MapearAgregadosAPresentacion_ConNull_DeberiaLanzarArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            DetallePagosTotalesPresentacionHelper.MapearAgregadosAPresentacion(null!));
    }
}
