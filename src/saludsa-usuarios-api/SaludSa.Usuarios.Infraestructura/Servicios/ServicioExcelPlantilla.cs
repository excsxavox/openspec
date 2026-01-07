using ClosedXML.Excel;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using System.Linq;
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
            var isSecondSheet = sheet.Name == "2.Base - Catálogo";
            var isThirdSheet = sheet.Name == "3.Plantilla para Carga Masiva";
            var sections = sheet.Sections ?? new List<SectionConfig>();
            var totalSections = sections.Count;

            for (int sectionIndex = 0; sectionIndex < totalSections; sectionIndex++)
            {
                var section = sections[sectionIndex];
                var isLastSection = sectionIndex == totalSections - 1;
                
                if (section.Type == "title")
                {
                    ws.Cell(row, 1).Value = section.Text;
                    ws.Range(row, 1, row, 6).Merge();
                    ws.Cell(row, 1).Style.Font.Bold = true;
                    ws.Cell(row, 1).Style.Font.FontSize = 16;
                    ws.Row(row).Height = 30;
                    row += 2;
                }

                if (section.Type == "subtitle")
                {
                    var subtitleCell = ws.Cell(row, 1);
                    subtitleCell.Value = section.Text;
                    ws.Range(row, 1, row, 6).Merge();
                    
                    // En la segunda hoja, los subtítulos no deben ser bold
                    if (!isSecondSheet)
                    {
                        subtitleCell.Style.Font.Bold = true;
                    }
                    subtitleCell.Style.Font.FontSize = 14;
                    row += 1;
                }

                if (section.Type == "paragraph" || section.Type == "note")
                {
                    var cell = ws.Cell(row, 1);
                    var text = section.Text ?? string.Empty;
                    var isFirstSheet = sheet.Name == "1.Guía de plantilla";
                    
                    // Prefijos que deben tener formato especial (bold y color verde azulado oscuro)
                    var prefixesToFormat = new[]
                    {
                        "Introducción:",
                        "Pasos recomendado para la carga:",
                        "Consideraciones sobre la Jerarquía:",
                        "Reglas importantes para la carga:"
                    };
                    
                    // Verificar si el texto contiene alguno de los prefijos para aplicar formato especial
                    var hasPrefix = prefixesToFormat.Any(prefix => 
                        text.Contains(prefix, StringComparison.OrdinalIgnoreCase));
                    
                    if (hasPrefix)
                    {
                        var richText = cell.CreateRichText();
                        var currentIndex = 0;
                        
                        // Buscar y formatear cada prefijo encontrado
                        foreach (var prefix in prefixesToFormat)
                        {
                            var prefixIndex = text.IndexOf(prefix, currentIndex, StringComparison.OrdinalIgnoreCase);
                            
                            if (prefixIndex >= 0)
                            {
                                // Agregar texto antes del prefijo si existe
                                if (prefixIndex > currentIndex)
                                {
                                    richText.AddText(text.Substring(currentIndex, prefixIndex - currentIndex));
                                }
                                
                                // Agregar el prefijo con formato (bold y color verde azulado oscuro)
                                var formattedText = richText.AddText(prefix);
                                formattedText.Bold = true;
                                formattedText.FontColor = XLColor.FromHtml("#008B8B"); // Verde azulado oscuro (Dark Cyan/Teal)
                                
                                // Actualizar el índice actual para continuar después del prefijo
                                currentIndex = prefixIndex + prefix.Length;
                            }
                        }
                        
                        // Agregar el resto del texto después del último prefijo formateado
                        if (currentIndex < text.Length)
                        {
                            richText.AddText(text.Substring(currentIndex));
                        }
                    }
                    else
                    {
                        // Si no contiene ningún prefijo, usar texto normal
                        cell.Value = text;
                    }
                    
                    ws.Range(row, 1, row, 6).Merge();
                    cell.Style.Alignment.WrapText = true;
                    cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
                    
                    // Configurar altura de fila para la primera hoja
                    if (isFirstSheet)
                    {
                        // Calcular altura basada en el número de líneas del texto
                        var lineCount = text.Split('\n').Length;
                        var estimatedHeight = Math.Max(30, lineCount * 15 + 10); // Mínimo 30, más altura por línea
                        ws.Row(row).Height = estimatedHeight;
                    }
                    
                    if (section.Type == "note")
                    {
                        cell.Style.Font.Italic = true;
                    }
                    row += 2;
                }

                if (section.Type == "table")
                {
                    // Verificar si es la tabla de la primera hoja con los headers específicos
                    var isFirstSheetTable = sheet.Name == "1.Guía de plantilla" &&
                        section.Headers != null &&
                        section.Headers.Count >= 4 &&
                        section.Headers[0] == "NOMBRE DEL CAMPO" &&
                        section.Headers[1] == "DESCRIPCIÓN" &&
                        section.Headers[2] == "OBLIGATORIO" &&
                        section.Headers[3] == "ORIGEN DEL VALOR";

                    var headerRowStart = row;
                    var headerRowEnd = row;
                    var dataRowsStart = row + 1;

                    if (section.Headers != null && section.Headers.Count > 0)
                    {
                        for (int i = 0; i < section.Headers.Count; i++)
                        {
                            var headerCell = ws.Cell(row, i + 1);
                            headerCell.Value = section.Headers[i];
                            headerCell.Style.Font.Bold = true;
                            
                            // Aplicar formato azul y texto blanco para tablas en la primera hoja, segunda hoja o tercera hoja
                            if (isFirstSheetTable || isSecondSheet || isThirdSheet)
                            {
                                headerCell.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#0070C0")); // Azul
                                headerCell.Style.Font.FontColor = XLColor.White; // Texto blanco
                            }
                            
                            // Configurar wrap text y altura para headers de la primera hoja
                            if (isFirstSheetTable)
                            {
                                headerCell.Style.Alignment.WrapText = true;
                                headerCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                            }
                        }
                        
                        // Configurar altura de fila para headers de la primera hoja
                        if (isFirstSheetTable)
                        {
                            ws.Row(row).Height = 30;
                        }
                        
                        headerRowEnd = row;
                        row++;
                    }

                    if (section.Rows != null && section.Rows.Count > 0)
                    {
                        foreach (var r in section.Rows)
                        {
                            for (int i = 0; i < r.Count; i++)
                            {
                                var dataCell = ws.Cell(row, i + 1);
                                dataCell.Value = r[i];
                                
                                // Aplicar fondo celeste a la primera columna en la tabla de la primera hoja
                                if (isFirstSheetTable && i == 0)
                                {
                                    dataCell.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#B4C6E7")); // Celeste (light blue)
                                }
                                
                                // Agregar bordes a todas las celdas en tablas de la segunda hoja o tercera hoja
                                if (isSecondSheet || isThirdSheet)
                                {
                                    dataCell.Style.Border.SetTopBorder(XLBorderStyleValues.Thin);
                                    dataCell.Style.Border.SetBottomBorder(XLBorderStyleValues.Thin);
                                    dataCell.Style.Border.SetLeftBorder(XLBorderStyleValues.Thin);
                                    dataCell.Style.Border.SetRightBorder(XLBorderStyleValues.Thin);
                                }
                                
                                // Configurar wrap text y altura para la primera hoja
                                if (isFirstSheetTable)
                                {
                                    dataCell.Style.Alignment.WrapText = true;
                                    dataCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
                                }
                            }
                            
                            // Configurar altura de fila para la tabla de la primera hoja
                            if (isFirstSheetTable)
                            {
                                ws.Row(row).Height = 25;
                            }
                            
                            row++;
                        }
                    }
                    
                    // Agregar bordes a los headers en tablas de la segunda hoja o tercera hoja
                    if ((isSecondSheet || isThirdSheet) && section.Headers != null && section.Headers.Count > 0)
                    {
                        for (int i = 0; i < section.Headers.Count; i++)
                        {
                            var headerCell = ws.Cell(headerRowStart, i + 1);
                            headerCell.Style.Border.SetTopBorder(XLBorderStyleValues.Thin);
                            headerCell.Style.Border.SetBottomBorder(XLBorderStyleValues.Thin);
                            headerCell.Style.Border.SetLeftBorder(XLBorderStyleValues.Thin);
                            headerCell.Style.Border.SetRightBorder(XLBorderStyleValues.Thin);
                        }
                    }

                    if (section.EmptyRows.HasValue && section.EmptyRows.Value > 0)
                    {
                        // Para la tercera hoja, solo agregar bordes a las primeras 10 filas
                        var rowsToBorder = isThirdSheet ? Math.Min(10, section.EmptyRows.Value) : section.EmptyRows.Value;
                        
                        for (int emptyRow = 0; emptyRow < section.EmptyRows.Value; emptyRow++)
                        {
                            if (section.Headers != null)
                            {
                                for (int col = 1; col <= section.Headers.Count; col++)
                                {
                                    var emptyCell = ws.Cell(row, col);
                                    emptyCell.Value = string.Empty;
                                    
                                    // Agregar bordes a celdas vacías en tablas de la segunda hoja o primeras 10 filas de la tercera hoja
                                    if (isSecondSheet || (isThirdSheet && emptyRow < rowsToBorder))
                                    {
                                        emptyCell.Style.Border.SetTopBorder(XLBorderStyleValues.Thin);
                                        emptyCell.Style.Border.SetBottomBorder(XLBorderStyleValues.Thin);
                                        emptyCell.Style.Border.SetLeftBorder(XLBorderStyleValues.Thin);
                                        emptyCell.Style.Border.SetRightBorder(XLBorderStyleValues.Thin);
                                    }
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
                            var headerCell = ws.Cell(row, i + 1);
                            headerCell.Value = section.Headers[i];
                            headerCell.Style.Font.Bold = true;
                            
                            // Aplicar formato azul y texto blanco para ejemplo en la segunda hoja (igual que las tablas)
                            if (isSecondSheet)
                            {
                                headerCell.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#0070C0")); // Azul
                                headerCell.Style.Font.FontColor = XLColor.White; // Texto blanco
                                headerCell.Style.Border.SetTopBorder(XLBorderStyleValues.Thin);
                                headerCell.Style.Border.SetBottomBorder(XLBorderStyleValues.Thin);
                                headerCell.Style.Border.SetLeftBorder(XLBorderStyleValues.Thin);
                                headerCell.Style.Border.SetRightBorder(XLBorderStyleValues.Thin);
                            }
                        }
                        row++;
                    }

                    if (section.Row != null && section.Row.Count > 0)
                    {
                        for (int i = 0; i < section.Row.Count; i++)
                        {
                            var dataCell = ws.Cell(row, i + 1);
                            dataCell.Value = section.Row[i];
                            
                            // Agregar bordes a todas las celdas en ejemplo de la segunda hoja
                            if (isSecondSheet)
                            {
                                dataCell.Style.Border.SetTopBorder(XLBorderStyleValues.Thin);
                                dataCell.Style.Border.SetBottomBorder(XLBorderStyleValues.Thin);
                                dataCell.Style.Border.SetLeftBorder(XLBorderStyleValues.Thin);
                                dataCell.Style.Border.SetRightBorder(XLBorderStyleValues.Thin);
                            }
                        }
                        row++;
                    }
                }
                
                // Agregar separación de 1 fila entre secciones en la segunda hoja (excepto después de la última sección)
                if (isSecondSheet && !isLastSection)
                {
                    row += 1;
                }
            }

            ws.Columns().AdjustToContents();
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}

