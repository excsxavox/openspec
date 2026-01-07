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
            ProcesarHoja(workbook, sheet);
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    /// <summary>
    /// Procesa una hoja completa del documento Excel
    /// </summary>
    private void ProcesarHoja(XLWorkbook workbook, SheetConfig sheet)
    {
        var ws = workbook.Worksheets.Add(sheet.Name);
        int row = 1;
        var contextoHoja = CrearContextoHoja(sheet.Name);
        var sections = sheet.Sections ?? new List<SectionConfig>();
        var totalSections = sections.Count;

        for (int sectionIndex = 0; sectionIndex < totalSections; sectionIndex++)
        {
            var section = sections[sectionIndex];
            var isLastSection = sectionIndex == totalSections - 1;
            
            row = ProcesarSeccion(ws, section, row, contextoHoja, isLastSection);
        }

        ws.Columns().AdjustToContents();
    }

    /// <summary>
    /// Crea el contexto de la hoja con información sobre qué tipo de hoja es
    /// </summary>
    private (bool IsSecondSheet, bool IsThirdSheet, bool IsFirstSheet) CrearContextoHoja(string sheetName)
    {
        return (
            IsSecondSheet: sheetName == "2.Base - Catálogo",
            IsThirdSheet: sheetName == "3.Plantilla para Carga Masiva",
            IsFirstSheet: sheetName == "1.Guía de plantilla"
        );
    }

    /// <summary>
    /// Procesa una sección individual y retorna la siguiente fila disponible
    /// </summary>
    private int ProcesarSeccion(IXLWorksheet ws, SectionConfig section, int row, 
        (bool IsSecondSheet, bool IsThirdSheet, bool IsFirstSheet) contextoHoja, bool isLastSection)
    {
        return section.Type switch
        {
            "title" => ProcesarTitulo(ws, section, row),
            "subtitle" => ProcesarSubtitulo(ws, section, row, contextoHoja.IsSecondSheet),
            "paragraph" or "note" => ProcesarParrafo(ws, section, row, contextoHoja.IsFirstSheet),
            "table" => ProcesarTabla(ws, section, row, contextoHoja),
            "example" => ProcesarEjemplo(ws, section, row, contextoHoja.IsSecondSheet),
            _ => row
        } + (contextoHoja.IsSecondSheet && !isLastSection ? 1 : 0);
    }

    /// <summary>
    /// Procesa una sección de tipo título
    /// </summary>
    private int ProcesarTitulo(IXLWorksheet ws, SectionConfig section, int row)
    {
        ws.Cell(row, 1).Value = section.Text;
        ws.Range(row, 1, row, 6).Merge();
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 1).Style.Font.FontSize = 16;
        ws.Row(row).Height = 30;
        return row + 2;
    }

    /// <summary>
    /// Procesa una sección de tipo subtítulo
    /// </summary>
    private int ProcesarSubtitulo(IXLWorksheet ws, SectionConfig section, int row, bool isSecondSheet)
    {
        var subtitleCell = ws.Cell(row, 1);
        subtitleCell.Value = section.Text;
        ws.Range(row, 1, row, 6).Merge();
        
        if (!isSecondSheet)
        {
            subtitleCell.Style.Font.Bold = true;
        }
        subtitleCell.Style.Font.FontSize = 14;
        return row + 1;
    }

    /// <summary>
    /// Procesa una sección de tipo párrafo o nota
    /// </summary>
    private int ProcesarParrafo(IXLWorksheet ws, SectionConfig section, int row, bool isFirstSheet)
    {
        var cell = ws.Cell(row, 1);
        var text = section.Text ?? string.Empty;
        
        AplicarFormatoTextoConPrefijos(cell, text);
        
        ws.Range(row, 1, row, 6).Merge();
        cell.Style.Alignment.WrapText = true;
        cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        
        if (isFirstSheet)
        {
            var lineCount = text.Split('\n').Length;
            var estimatedHeight = Math.Max(30, lineCount * 15 + 10);
            ws.Row(row).Height = estimatedHeight;
        }
        
        if (section.Type == "note")
        {
            cell.Style.Font.Italic = true;
        }
        
        return row + 2;
    }

    /// <summary>
    /// Aplica formato de texto con prefijos especiales
    /// </summary>
    private void AplicarFormatoTextoConPrefijos(IXLCell cell, string text)
    {
        var prefixesToFormat = new[]
        {
            "Introducción:",
            "Pasos recomendado para la carga:",
            "Consideraciones sobre la Jerarquía:",
            "Reglas importantes para la carga:"
        };
        
        var hasPrefix = prefixesToFormat.Any(prefix => 
            text.Contains(prefix, StringComparison.OrdinalIgnoreCase));
        
        if (!hasPrefix)
        {
            cell.Value = text;
            return;
        }
        
        var richText = cell.CreateRichText();
        var currentIndex = 0;
        
        foreach (var prefix in prefixesToFormat)
        {
            var prefixIndex = text.IndexOf(prefix, currentIndex, StringComparison.OrdinalIgnoreCase);
            
            if (prefixIndex < 0) continue;
            
            if (prefixIndex > currentIndex)
            {
                richText.AddText(text.Substring(currentIndex, prefixIndex - currentIndex));
            }
            
            var formattedText = richText.AddText(prefix);
            formattedText.Bold = true;
            formattedText.FontColor = XLColor.FromHtml("#008B8B");
            
            currentIndex = prefixIndex + prefix.Length;
        }
        
        if (currentIndex < text.Length)
        {
            richText.AddText(text.Substring(currentIndex));
        }
    }

    /// <summary>
    /// Procesa una sección de tipo tabla
    /// </summary>
    private int ProcesarTabla(IXLWorksheet ws, SectionConfig section, int row, 
        (bool IsSecondSheet, bool IsThirdSheet, bool IsFirstSheet) contextoHoja)
    {
        var isFirstSheetTable = EsTablaPrimeraHoja(section, contextoHoja.IsFirstSheet);
        var headerRowStart = row;

        if (section.Headers != null && section.Headers.Count > 0)
        {
            ProcesarHeadersTabla(ws, section.Headers, row, isFirstSheetTable, contextoHoja);
            row++;
        }

        if (section.Rows != null && section.Rows.Count > 0)
        {
            row = ProcesarFilasTabla(ws, section, row, contextoHoja, isFirstSheetTable);
        }
        
        AplicarBordesHeaders(ws, section.Headers, headerRowStart, contextoHoja);
        row = ProcesarFilasVacias(ws, section, row, contextoHoja);
        
        return row;
    }

    /// <summary>
    /// Verifica si es la tabla de la primera hoja
    /// </summary>
    private bool EsTablaPrimeraHoja(SectionConfig section, bool isFirstSheet)
    {
        return isFirstSheet &&
            section.Headers != null &&
            section.Headers.Count >= 4 &&
            section.Headers[0] == "NOMBRE DEL CAMPO" &&
            section.Headers[1] == "DESCRIPCIÓN" &&
            section.Headers[2] == "OBLIGATORIO" &&
            section.Headers[3] == "ORIGEN DEL VALOR";
    }

    /// <summary>
    /// Procesa los headers de una tabla
    /// </summary>
    private void ProcesarHeadersTabla(IXLWorksheet ws, List<string> headers, int row, 
        bool isFirstSheetTable, (bool IsSecondSheet, bool IsThirdSheet, bool IsFirstSheet) contextoHoja)
    {
        for (int i = 0; i < headers.Count; i++)
        {
            var headerCell = ws.Cell(row, i + 1);
            headerCell.Value = headers[i];
            headerCell.Style.Font.Bold = true;
            
            if (isFirstSheetTable || contextoHoja.IsSecondSheet || contextoHoja.IsThirdSheet)
            {
                headerCell.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#0070C0"));
                headerCell.Style.Font.FontColor = XLColor.White;
            }
            
            if (isFirstSheetTable)
            {
                headerCell.Style.Alignment.WrapText = true;
                headerCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            }
        }
        
        if (isFirstSheetTable)
        {
            ws.Row(row).Height = 30;
        }
    }

    /// <summary>
    /// Procesa las filas de datos de una tabla
    /// </summary>
    private int ProcesarFilasTabla(IXLWorksheet ws, SectionConfig section, int row, 
        (bool IsSecondSheet, bool IsThirdSheet, bool IsFirstSheet) contextoHoja, bool isFirstSheetTable)
    {
        var isZonificacionTable = EsTablaZonificacion(section, contextoHoja.IsSecondSheet);

        if (isZonificacionTable)
        {
            ProcesarTablaZonificacionConAgrupacion(ws, section.Rows!, row, section.Headers?.Count ?? 0);
            return row + section.Rows!.Count;
        }

        return ProcesarFilasTablaNormal(ws, section.Rows!, row, contextoHoja, isFirstSheetTable);
    }

    /// <summary>
    /// Verifica si es la tabla de zonificación
    /// </summary>
    private bool EsTablaZonificacion(SectionConfig section, bool isSecondSheet)
    {
        return isSecondSheet &&
            section.Headers != null &&
            section.Headers.Count >= 4 &&
            section.Headers.Count % 2 == 0 &&
            section.Headers[0] == "COD";
    }

    /// <summary>
    /// Procesa las filas de una tabla normal (sin agrupación)
    /// </summary>
    private int ProcesarFilasTablaNormal(IXLWorksheet ws, List<List<string>> rows, int row, 
        (bool IsSecondSheet, bool IsThirdSheet, bool IsFirstSheet) contextoHoja, bool isFirstSheetTable)
    {
        foreach (var r in rows)
        {
            for (int i = 0; i < r.Count; i++)
            {
                var dataCell = ws.Cell(row, i + 1);
                dataCell.Value = r[i];
                
                if (isFirstSheetTable && i == 0)
                {
                    dataCell.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#B4C6E7"));
                }
                
                if (contextoHoja.IsSecondSheet || contextoHoja.IsThirdSheet)
                {
                    AplicarBordesCelda(dataCell);
                }
                
                if (isFirstSheetTable)
                {
                    dataCell.Style.Alignment.WrapText = true;
                    dataCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
                }
            }
            
            if (isFirstSheetTable)
            {
                ws.Row(row).Height = 25;
            }
            
            row++;
        }
        
        return row;
    }

    /// <summary>
    /// Aplica bordes a una celda
    /// </summary>
    private void AplicarBordesCelda(IXLCell cell)
    {
        cell.Style.Border.SetTopBorder(XLBorderStyleValues.Thin);
        cell.Style.Border.SetBottomBorder(XLBorderStyleValues.Thin);
        cell.Style.Border.SetLeftBorder(XLBorderStyleValues.Thin);
        cell.Style.Border.SetRightBorder(XLBorderStyleValues.Thin);
    }

    /// <summary>
    /// Aplica bordes a los headers de una tabla
    /// </summary>
    private void AplicarBordesHeaders(IXLWorksheet ws, List<string>? headers, int headerRowStart, 
        (bool IsSecondSheet, bool IsThirdSheet, bool IsFirstSheet) contextoHoja)
    {
        if ((!contextoHoja.IsSecondSheet && !contextoHoja.IsThirdSheet) || headers == null || headers.Count == 0)
        {
            return;
        }

        for (int i = 0; i < headers.Count; i++)
        {
            AplicarBordesCelda(ws.Cell(headerRowStart, i + 1));
        }
    }

    /// <summary>
    /// Procesa las filas vacías de una tabla
    /// </summary>
    private int ProcesarFilasVacias(IXLWorksheet ws, SectionConfig section, int row, 
        (bool IsSecondSheet, bool IsThirdSheet, bool IsFirstSheet) contextoHoja)
    {
        if (!section.EmptyRows.HasValue || section.EmptyRows.Value <= 0)
        {
            return row;
        }

        var rowsToBorder = contextoHoja.IsThirdSheet ? Math.Min(10, section.EmptyRows.Value) : section.EmptyRows.Value;
        
        for (int emptyRow = 0; emptyRow < section.EmptyRows.Value; emptyRow++)
        {
            if (section.Headers == null) continue;
            
            for (int col = 1; col <= section.Headers.Count; col++)
            {
                var emptyCell = ws.Cell(row, col);
                emptyCell.Value = string.Empty;
                
                if (contextoHoja.IsSecondSheet || (contextoHoja.IsThirdSheet && emptyRow < rowsToBorder))
                {
                    AplicarBordesCelda(emptyCell);
                }
            }
            row++;
        }
        
        return row;
    }

    /// <summary>
    /// Procesa una sección de tipo ejemplo
    /// </summary>
    private int ProcesarEjemplo(IXLWorksheet ws, SectionConfig section, int row, bool isSecondSheet)
    {
        if (section.Headers != null && section.Headers.Count > 0)
        {
            ProcesarHeadersEjemplo(ws, section.Headers, row, isSecondSheet);
            row++;
        }

        if (section.Row != null && section.Row.Count > 0)
        {
            ProcesarFilaEjemplo(ws, section.Row, row, isSecondSheet);
            row++;
        }
        
        return row;
    }

    /// <summary>
    /// Procesa los headers de un ejemplo
    /// </summary>
    private void ProcesarHeadersEjemplo(IXLWorksheet ws, List<string> headers, int row, bool isSecondSheet)
    {
        for (int i = 0; i < headers.Count; i++)
        {
            var headerCell = ws.Cell(row, i + 1);
            headerCell.Value = headers[i];
            headerCell.Style.Font.Bold = true;
            
            if (isSecondSheet)
            {
                headerCell.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#0070C0"));
                headerCell.Style.Font.FontColor = XLColor.White;
                AplicarBordesCelda(headerCell);
            }
        }
    }

    /// <summary>
    /// Procesa la fila de datos de un ejemplo
    /// </summary>
    private void ProcesarFilaEjemplo(IXLWorksheet ws, List<string> rowData, int row, bool isSecondSheet)
    {
        for (int i = 0; i < rowData.Count; i++)
        {
            var dataCell = ws.Cell(row, i + 1);
            dataCell.Value = rowData[i];
            
            if (isSecondSheet)
            {
                AplicarBordesCelda(dataCell);
            }
        }
    }

    /// <summary>
    /// Procesa la tabla de zonificación con agrupación de celdas para valores repetidos
    /// Agrupa jerárquicamente: las regiones agrupan sus zonas y agencias, las zonas agrupan sus agencias
    /// </summary>
    private void ProcesarTablaZonificacionConAgrupacion(IXLWorksheet ws, List<List<string>> rows, int startRow, int columnCount)
    {
        if (rows == null || !rows.Any() || columnCount == 0)
        {
            return;
        }

        EscribirFilasZonificacion(ws, rows, startRow, columnCount);
        AplicarAgrupacionCeldas(ws, rows, startRow, columnCount);
    }

    /// <summary>
    /// Escribe todas las filas de zonificación con formato
    /// </summary>
    private void EscribirFilasZonificacion(IXLWorksheet ws, List<List<string>> rows, int startRow, int columnCount)
    {
        int currentRow = startRow;
        foreach (var row in rows)
        {
            for (int col = 0; col < row.Count && col < columnCount; col++)
            {
                var cell = ws.Cell(currentRow, col + 1);
                cell.Value = row[col];
                AplicarBordesCelda(cell);
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            }
            currentRow++;
        }
    }

    /// <summary>
    /// Aplica la agrupación de celdas para valores repetidos jerárquicamente
    /// </summary>
    private void AplicarAgrupacionCeldas(IXLWorksheet ws, List<List<string>> rows, int startRow, int columnCount)
    {
        for (int nivel = 0; nivel < columnCount; nivel += 2)
        {
            if (nivel + 1 >= columnCount) break;
            
            AgruparNivel(ws, rows, startRow, nivel);
        }
    }

    /// <summary>
    /// Agrupa las celdas de un nivel específico
    /// </summary>
    private void AgruparNivel(IXLWorksheet ws, List<List<string>> rows, int startRow, int nivel)
    {
        int inicioGrupo = startRow;
        
        for (int fila = 0; fila < rows.Count; fila++)
        {
            if (fila >= rows.Count || nivel >= rows[fila].Count) continue;
            
            if (DetectarCambioGrupo(rows, fila, nivel))
            {
                if (fila > 0)
                {
                    int finGrupo = startRow + fila - 1;
                    if (finGrupo >= inicioGrupo)
                    {
                        AplicarMergeCelda(ws, inicioGrupo, finGrupo, nivel);
                    }
                    inicioGrupo = startRow + fila;
                }
            }
        }
        
        AplicarMergeUltimoGrupo(ws, rows, startRow, inicioGrupo, nivel);
    }

    /// <summary>
    /// Detecta si hay un cambio de grupo comparando con la fila anterior
    /// </summary>
    private bool DetectarCambioGrupo(List<List<string>> rows, int fila, int nivel)
    {
        if (fila == 0 || fila - 1 >= rows.Count)
        {
            return false;
        }

        var claveActual = ConstruirClaveJerarquica(rows[fila], nivel);
        var valorActual = rows[fila][nivel] ?? string.Empty;
        var claveAnterior = ConstruirClaveJerarquica(rows[fila - 1], nivel);
        var valorAnterior = rows[fila - 1][nivel] ?? string.Empty;
        
        return claveActual != claveAnterior || valorActual != valorAnterior;
    }

    /// <summary>
    /// Aplica merge al último grupo de un nivel
    /// </summary>
    private void AplicarMergeUltimoGrupo(IXLWorksheet ws, List<List<string>> rows, int startRow, int inicioGrupo, int nivel)
    {
        if (rows.Count == 0) return;
        
        int finGrupo = startRow + rows.Count - 1;
        if (finGrupo >= inicioGrupo)
        {
            AplicarMergeCelda(ws, inicioGrupo, finGrupo, nivel);
        }
    }

    /// <summary>
    /// Construye una clave jerárquica concatenando todos los valores de niveles superiores al nivel actual
    /// </summary>
    private string ConstruirClaveJerarquica(List<string> fila, int nivelMaximo)
    {
        var clave = new System.Text.StringBuilder();
        for (int i = 0; i < nivelMaximo && i < fila.Count; i++)
        {
            clave.Append(fila[i] ?? string.Empty);
            clave.Append("|");
        }
        return clave.ToString();
    }

    /// <summary>
    /// Aplica merge a las celdas COD y NOMBRE de un nivel específico
    /// </summary>
    private void AplicarMergeCelda(IXLWorksheet ws, int inicioFila, int finFila, int nivel)
    {
        // Merge de COD (columna nivel + 1 porque Excel es 1-based)
        ws.Range(inicioFila, nivel + 1, finFila, nivel + 1).Merge();
        var cellCod = ws.Cell(inicioFila, nivel + 1);
        cellCod.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        cellCod.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        
        // Merge de NOMBRE (columna nivel + 2)
        ws.Range(inicioFila, nivel + 2, finFila, nivel + 2).Merge();
        var cellNombre = ws.Cell(inicioFila, nivel + 2);
        cellNombre.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        cellNombre.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
    }
}

