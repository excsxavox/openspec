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

        var doc = JsonSerializer.Deserialize<ExcelDocument>(jsonConfig, _jsonOptions)
            ?? throw new InvalidOperationException("No se pudo deserializar la configuración JSON");

        if (doc.Sheets == null || doc.Sheets.Count == 0)
        {
            throw new InvalidOperationException("La configuración debe contener al menos una hoja");
        }

        using var workbook = new XLWorkbook();

        foreach (var sheet in doc.Sheets)
        {
            var ws = workbook.Worksheets.Add(sheet.Name);
            int row = 1;

            foreach (var section in sheet.Sections)
            {
                if (section.Type == "title")
                {
                    ws.Cell(row, 1).Value = section.Text;
                    ws.Range(row, 1, row, 6).Merge();
                    ws.Cell(row, 1).Style.Font.Bold = true;
                    ws.Cell(row, 1).Style.Font.FontSize = 16;
                    row += 2;
                }

                if (section.Type == "subtitle")
                {
                    ws.Cell(row, 1).Value = section.Text;
                    ws.Range(row, 1, row, 6).Merge();
                    ws.Cell(row, 1).Style.Font.Bold = true;
                    ws.Cell(row, 1).Style.Font.FontSize = 14;
                    row += 1;
                }

                if (section.Type == "paragraph" || section.Type == "note")
                {
                    ws.Cell(row, 1).Value = section.Text;
                    ws.Range(row, 1, row, 6).Merge();
                    ws.Cell(row, 1).Style.Alignment.WrapText = true;
                    if (section.Type == "note")
                    {
                        ws.Cell(row, 1).Style.Font.Italic = true;
                    }
                    row += 2;
                }

                if (section.Type == "table")
                {
                    if (section.Headers != null && section.Headers.Count > 0)
                    {
                        for (int i = 0; i < section.Headers.Count; i++)
                        {
                            ws.Cell(row, i + 1).Value = section.Headers[i];
                            ws.Cell(row, i + 1).Style.Font.Bold = true;
                        }
                        row++;
                    }

                    if (section.Rows != null && section.Rows.Count > 0)
                    {
                        foreach (var r in section.Rows)
                        {
                            for (int i = 0; i < r.Count; i++)
                            {
                                ws.Cell(row, i + 1).Value = r[i];
                            }
                            row++;
                        }
                    }

                    if (section.EmptyRows.HasValue && section.EmptyRows.Value > 0)
                    {
                        for (int emptyRow = 0; emptyRow < section.EmptyRows.Value; emptyRow++)
                        {
                            if (section.Headers != null)
                            {
                                for (int col = 1; col <= section.Headers.Count; col++)
                                {
                                    ws.Cell(row, col).Value = string.Empty;
                                }
                            }
                            row++;
                        }
                    }
                }

                if (section.Type == "example")
                {
                    if (section.Headers != null && section.Headers.Count > 0)
                    {
                        for (int i = 0; i < section.Headers.Count; i++)
                        {
                            ws.Cell(row, i + 1).Value = section.Headers[i];
                            ws.Cell(row, i + 1).Style.Font.Bold = true;
                        }
                        row++;
                    }

                    if (section.Row != null && section.Row.Count > 0)
                    {
                        for (int i = 0; i < section.Row.Count; i++)
                        {
                            ws.Cell(row, i + 1).Value = section.Row[i];
                        }
                        row++;
                    }
                }
            }

            ws.Columns().AdjustToContents();
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}

