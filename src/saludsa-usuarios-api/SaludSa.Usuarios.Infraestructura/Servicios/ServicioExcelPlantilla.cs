using ClosedXML.Excel;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using System.Text.Json;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para generar plantillas Excel desde configuración JSON
/// </summary>
public class ServicioExcelPlantilla : IServicioExcelPlantilla
{
    private readonly JsonSerializerOptions _jsonOptions;

    public ServicioExcelPlantilla()
    {
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
    }

    /// <summary>
    /// Genera un archivo Excel a partir de una configuración JSON
    /// </summary>
    /// <param name="jsonConfig">Configuración en formato JSON</param>
    /// <returns>Array de bytes con el contenido del archivo Excel</returns>
    public byte[] GenerarExcelDesdeJson(string jsonConfig)
    {
        if (string.IsNullOrWhiteSpace(jsonConfig))
        {
            throw new ArgumentException("La configuración JSON no puede estar vacía", nameof(jsonConfig));
        }

        var config = JsonSerializer.Deserialize<ExcelTemplateConfig>(jsonConfig, _jsonOptions)
            ?? throw new InvalidOperationException("No se pudo deserializar la configuración JSON");

        if (config.Guide == null || config.Catalog == null || config.Template == null)
        {
            throw new InvalidOperationException("La configuración debe contener Guide, Catalog y Template");
        }

        using var workbook = new XLWorkbook();

        // ============================
        // GUIDE SHEET
        // ============================
        var guide = workbook.Worksheets.Add("1.Guía de plantilla");
        CrearHojaGuia(guide, config.Guide);

        // ============================
        // CATALOG SHEET
        // ============================
        var catalog = workbook.Worksheets.Add("2.Base - Catálogo");
        CrearHojaCatalogo(catalog, config.Catalog);

        // ============================
        // TEMPLATE SHEET
        // ============================
        var template = workbook.Worksheets.Add("3.Plantilla para Carga Masiva");
        CrearHojaPlantilla(template, config.Template);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private void CrearHojaGuia(IXLWorksheet worksheet, GuideConfig guide)
    {
        // Encabezados
        for (int i = 0; i < guide.Columns.Length; i++)
        {
            worksheet.Cell(1, i + 1).Value = guide.Columns[i];
        }

        worksheet.Row(1).Style.Font.Bold = true;

        // Filas de datos
        int row = 2;
        foreach (var dataRow in guide.Rows)
        {
            for (int col = 0; col < guide.Columns.Length; col++)
            {
                var columnName = guide.Columns[col];
                worksheet.Cell(row, col + 1).Value = dataRow.ContainsKey(columnName) 
                    ? dataRow[columnName] 
                    : string.Empty;
            }
            row++;
        }

        worksheet.Columns().AdjustToContents();
    }

    private void CrearHojaCatalogo(IXLWorksheet worksheet, CatalogConfig catalog)
    {
        // Encabezados
        for (int i = 0; i < catalog.Columns.Length; i++)
        {
            worksheet.Cell(1, i + 1).Value = catalog.Columns[i];
        }

        worksheet.Row(1).Style.Font.Bold = true;

        // Filas de datos
        int row = 2;
        foreach (var dataRow in catalog.Rows)
        {
            for (int col = 0; col < catalog.Columns.Length; col++)
            {
                var columnName = catalog.Columns[col];
                worksheet.Cell(row, col + 1).Value = dataRow.ContainsKey(columnName) 
                    ? dataRow[columnName] 
                    : string.Empty;
            }
            row++;
        }

        worksheet.Columns().AdjustToContents();
    }

    private void CrearHojaPlantilla(IXLWorksheet worksheet, TemplateConfig template)
    {
        // Encabezados
        for (int i = 0; i < template.Columns.Count; i++)
        {
            worksheet.Cell(1, i + 1).Value = template.Columns[i].Label;
        }

        // Estilo de encabezados
        worksheet.Range(1, 1, 1, template.Columns.Count)
            .Style.Font.Bold
            .Fill.SetBackgroundColor(XLColor.LightGray);

        // Filas vacías
        for (int row = 2; row <= template.EmptyRows + 1; row++)
        {
            for (int col = 1; col <= template.Columns.Count; col++)
            {
                worksheet.Cell(row, col).Value = string.Empty;
            }
        }

        worksheet.Columns().AdjustToContents();
    }
}

