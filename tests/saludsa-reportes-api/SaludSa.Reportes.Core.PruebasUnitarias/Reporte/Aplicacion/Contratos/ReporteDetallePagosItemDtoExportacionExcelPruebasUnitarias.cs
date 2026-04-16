using System.Reflection;
using Reportes.Aplicacion.DTOs;
using SaludSa.Compartido.Utilities;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.Contratos;

/// <summary>
/// Contrato de columnas del Excel de Detalle de Pagos (reflexión sobre <see cref="ExcelColumnAttribute"/>).
/// </summary>
public class ReporteDetallePagosItemDtoExportacionExcelPruebasUnitarias
{
    /// <summary>
    /// El builder de Excel usa propiedades con Order &gt; 0 y sin Hidden; debe coincidir con el listado de negocio.
    /// </summary>
    [Fact]
    public void ColumnasVisiblesExcel_DebenSer17EnOrdenYNombresEsperados()
    {
        var propiedades = typeof(ReporteDetallePagosItemDto).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var columnasVisibles = propiedades
            .Select(p => new { Propiedad = p, Atributo = p.GetCustomAttribute<ExcelColumnAttribute>() })
            .Where(x => x.Atributo != null && !x.Atributo.Hidden && x.Atributo.Order > 0)
            .OrderBy(x => x.Atributo!.Order)
            .ToList();

        var encabezadosEsperados = new[]
        {
            "N° PÓLIZA",
            "N° CERTIFICADO",
            "TIPO IDENTIFICACIÓN",
            "NÚMERO IDENTIFICACIÓN",
            "NOMBRE TITULAR",
            "TIPO DE CUENTA",
            "FECHA EFECTIVA DE PAGO",
            "PRIMA TOTAL",
            "IMPUESTO RETENIDO",
            "PRIMA SIN RETENCIÓN",
            "COBRO TARJETA",
            "GRUPO PRODUCTO",
            "PRODUCTO",
            "PLAN",
            "CONTRATANTE",
            "FECHA COBERTURA DESDE",
            "FECHA REAL DEL PRIMER PAGO"
        };

        Assert.Equal(encabezadosEsperados.Length, columnasVisibles.Count);

        for (var i = 0; i < encabezadosEsperados.Length; i++)
        {
            var col = columnasVisibles[i];
            Assert.Equal(i + 1, col.Atributo!.Order);
            Assert.Equal(encabezadosEsperados[i], col.Atributo.Name);
        }
    }

    /// <summary>
    /// Cualquier propiedad que no sea una de las 17 columnas exportadas debe ir con <c>Hidden=true</c>
    /// (evita que <c>ExcelReporteBuilder</c> las añada al final como columnas extra).
    /// </summary>
    [Fact]
    public void PropiedadesNoExportadas_DebenTenerExcelColumnHidden()
    {
        var propiedades = typeof(ReporteDetallePagosItemDto).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        foreach (var p in propiedades)
        {
            var attr = p.GetCustomAttribute<ExcelColumnAttribute>();
            Assert.NotNull(attr);
            var esColumnaExportada = !attr!.Hidden && attr.Order > 0;
            if (esColumnaExportada)
                continue;

            Assert.True(attr.Hidden,
                $"La propiedad {p.Name} debe tener ExcelColumn(Hidden=true) si no forma parte de las columnas exportadas.");
        }
    }
}
