using System.Reflection;
using Reportes.Aplicacion.DTOs;
using SaludSa.Compartido.Utilities;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.Contratos;

/// <summary>
/// Contrato de columnas del Excel de Cuotas Cobradas (reflexión sobre <see cref="ExcelColumnAttribute"/>).
/// La columna visible &quot;FECHA DESDE&quot; debe tomar los valores de <see cref="ReporteCuotasCobradasItemDto.FechaPrimerPago"/>;
/// <see cref="ReporteCuotasCobradasItemDto.FechaCoberturaDesde"/> no debe exportarse.
/// </summary>
public class ReporteCuotasCobradasItemDtoExportacionExcelPruebasUnitarias
{
    /// <summary>
    /// La cobertura desde no debe generar columna en Excel (los datos de primer pago usan el encabezado FECHA DESDE).
    /// </summary>
    [Fact]
    public void FechaCoberturaDesde_AtributoExcel_DebeOcultarColumna_ResultadoHiddenTrue()
    {
        var propiedad = typeof(ReporteCuotasCobradasItemDto).GetProperty(
            nameof(ReporteCuotasCobradasItemDto.FechaCoberturaDesde),
            BindingFlags.Public | BindingFlags.Instance);

        Assert.NotNull(propiedad);
        var attr = propiedad!.GetCustomAttribute<ExcelColumnAttribute>();
        Assert.NotNull(attr);
        Assert.True(attr!.Hidden);
    }

    /// <summary>
    /// El primer pago se exporta con el mismo encabezado que antes tenía la cobertura desde, orden 4.
    /// </summary>
    [Fact]
    public void FechaPrimerPago_AtributoExcel_DebeUsarEncabezadoFechaDesdeConOrder4()
    {
        var propiedad = typeof(ReporteCuotasCobradasItemDto).GetProperty(
            nameof(ReporteCuotasCobradasItemDto.FechaPrimerPago),
            BindingFlags.Public | BindingFlags.Instance);

        Assert.NotNull(propiedad);
        var attr = propiedad!.GetCustomAttribute<ExcelColumnAttribute>();
        Assert.NotNull(attr);
        Assert.False(attr!.Hidden);
        Assert.Equal("FECHA DESDE", attr.Name);
        Assert.Equal(4, attr.Order);
    }

    /// <summary>
    /// Propiedades con <c>Order &gt; 0</c> y sin <c>Hidden</c> definen el bloque ordenado del Excel (mismo criterio que otros reportes).
    /// </summary>
    [Fact]
    public void ColumnasVisiblesExcel_OrderMayorQueCero_DebeSer9ConEncabezadosEsperados()
    {
        var propiedades = typeof(ReporteCuotasCobradasItemDto).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var columnasVisibles = propiedades
            .Select(p => new { Propiedad = p, Atributo = p.GetCustomAttribute<ExcelColumnAttribute>() })
            .Where(x => x.Atributo != null && !x.Atributo.Hidden && x.Atributo.Order > 0)
            .OrderBy(x => x.Atributo!.Order)
            .ToList();

        var encabezadosEsperados = new[]
        {
            "ID VENDEDOR",
            "NOMBRE VENDEDOR",
            "CUOTAS COBRADAS",
            "FECHA DESDE",
            "FECHA REAL ÚLTIMO PAGO",
            "ESTADO",
            "MOTIVO CANCELACIÓN",
            "IDENTIFICACIÓN CONTRATANTE",
            "NOMBRE CONTRATANTE"
        };

        Assert.Equal(encabezadosEsperados.Length, columnasVisibles.Count);

        for (var i = 0; i < encabezadosEsperados.Length; i++)
        {
            var col = columnasVisibles[i];
            Assert.Equal(i + 1, col.Atributo!.Order);
            Assert.Equal(encabezadosEsperados[i], col.Atributo.Name);
        }

        Assert.Equal(nameof(ReporteCuotasCobradasItemDto.FechaPrimerPago), columnasVisibles[3].Propiedad.Name);
    }
}
