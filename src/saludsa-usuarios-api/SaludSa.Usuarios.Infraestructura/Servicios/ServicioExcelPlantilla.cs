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
    private static readonly string[] PrefijosParaFormato = new[]
    {
        "Introducción:",
        "Pasos recomendado para la carga:",
        "Consideraciones sobre la Jerarquía:",
        "Reglas importantes para la carga:"
    };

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
    private static void ProcesarHoja(XLWorkbook workbook, SheetConfig sheet)
    {
        var ws = workbook.Worksheets.Add(sheet.Name);
        int row = 1;
        var contextoHoja = CrearContextoHoja(sheet.Name);
        var sections = sheet.Sections ?? new List<SectionConfig>();
        var totalSections = sections.Count;

        int? filaParrafoAnterior = null;
        for (int sectionIndex = 0; sectionIndex < totalSections; sectionIndex++)
        {
            var section = sections[sectionIndex];
            var isLastSection = sectionIndex == totalSections - 1;
            
            var nuevaFila = ProcesarSeccion(ws, section, row, contextoHoja, isLastSection, filaParrafoAnterior);
            
            // Si es un párrafo, guardar la fila donde se escribió (no la siguiente)
            if (section.Type == "paragraph")
            {
                filaParrafoAnterior = row;
            }
            
            // Si no es una nota en primera hoja, avanzar la fila normalmente
            if (!(contextoHoja.IsFirstSheet && section.Type == "note"))
            {
                row = nuevaFila;
            }
        }

        // Ajustar columnas según el tipo de hoja
        if (contextoHoja.IsThirdSheet)
        {
            AjustarColumnasTerceraHoja(ws);
        }
        else
        {
            ws.Columns().AdjustToContents();
        }
    }

    /// <summary>
    /// Ajusta las columnas de la tercera hoja: columna A reducida y vacía, columnas de tabla ampliadas
    /// </summary>
    private static void AjustarColumnasTerceraHoja(IXLWorksheet ws)
    {
        // Reducir columna A (dejar vacía y con ancho mínimo)
        ws.Column(1).Width = 3;
        
        // Ajustar automáticamente las columnas de la tabla (desde columna B en adelante)
        var columnasUsadas = ws.ColumnsUsed().Where(c => c.ColumnNumber() > 1);
        foreach (var columna in columnasUsadas)
        {
            columna.AdjustToContents();
            // Ampliar un poco más las columnas para mejor legibilidad
            if (columna.Width < 15)
            {
                columna.Width = 15;
            }
            else
            {
                columna.Width += 3;
            }
        }
    }

    /// <summary>
    /// Crea el contexto de la hoja con información sobre qué tipo de hoja es
    /// </summary>
    private static (bool IsSecondSheet, bool IsThirdSheet, bool IsFirstSheet) CrearContextoHoja(string sheetName)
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
    private static int ProcesarSeccion(IXLWorksheet ws, SectionConfig section, int row, 
        (bool IsSecondSheet, bool IsThirdSheet, bool IsFirstSheet) contextoHoja, bool isLastSection, int? filaAnterior = null)
    {
        var columnaInicio = contextoHoja.IsThirdSheet ? 2 : 1; // Columna B para tercera hoja
        
        // Para notas en la primera hoja, usar la fila anterior (misma fila que el párrafo anterior)
        if (contextoHoja.IsFirstSheet && section.Type == "note" && filaAnterior.HasValue)
        {
            return ProcesarParrafo(ws, section, filaAnterior.Value, contextoHoja.IsFirstSheet, columnaInicio, contextoHoja.IsThirdSheet);
        }
        
        return section.Type switch
        {
            "title" => ProcesarTitulo(ws, section, row, columnaInicio),
            "subtitle" => ProcesarSubtitulo(ws, section, row, contextoHoja.IsSecondSheet, columnaInicio),
            "paragraph" or "note" => ProcesarParrafo(ws, section, row, contextoHoja.IsFirstSheet, columnaInicio, contextoHoja.IsThirdSheet),
            "table" => ProcesarTabla(ws, section, row, contextoHoja),
            "example" => ProcesarEjemplo(ws, section, row, contextoHoja.IsSecondSheet),
            _ => row
        } + (contextoHoja.IsSecondSheet && !isLastSection ? 1 : 0);
    }

    /// <summary>
    /// Procesa una sección de tipo título
    /// </summary>
    private static int ProcesarTitulo(IXLWorksheet ws, SectionConfig section, int row, int columnaInicio = 1)
    {
        ws.Cell(row, columnaInicio).Value = section.Text;
        ws.Range(row, columnaInicio, row, columnaInicio + 5).Merge();
        ws.Cell(row, columnaInicio).Style.Font.Bold = true;
        ws.Cell(row, columnaInicio).Style.Font.FontSize = 16;
        ws.Row(row).Height = 30;
        return row + 2;
    }

    /// <summary>
    /// Procesa una sección de tipo subtítulo
    /// </summary>
    private static int ProcesarSubtitulo(IXLWorksheet ws, SectionConfig section, int row, bool isSecondSheet, int columnaInicio = 1)
    {
        var subtitleCell = ws.Cell(row, columnaInicio);
        subtitleCell.Value = section.Text;
        ws.Range(row, columnaInicio, row, columnaInicio + 5).Merge();
        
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
    private static int ProcesarParrafo(IXLWorksheet ws, SectionConfig section, int row, bool isFirstSheet, int columnaInicio = 1, bool isThirdSheet = false)
    {
        var text = section.Text ?? string.Empty;
        
        // Para notas en la primera hoja, posición especial en columna E con fondo morado claro
        if (isFirstSheet && section.Type == "note")
        {
            return ProcesarNotaPrimeraHoja(ws, section, row);
        }
        
        // Para la tercera hoja, las notas van en la columna E (columna 5)
        var columnaNota = isThirdSheet && section.Type == "note" ? 5 : columnaInicio;
        var cell = ws.Cell(row, columnaNota);
        
        AplicarFormatoTextoConPrefijos(cell, text);
        
        // Para notas en tercera hoja, no hacer merge, solo usar la celda E
        if (isThirdSheet && section.Type == "note")
        {
            // No hacer merge, solo usar la celda E
        }
        else if (isFirstSheet && section.Type == "paragraph")
        {
            // Para párrafos en la primera hoja, hacer merge solo hasta la columna D (4) para dejar espacio para la nota
            ws.Range(row, columnaInicio, row, 4).Merge(); // A-D
        }
        else
        {
            ws.Range(row, columnaInicio, row, columnaInicio + 5).Merge();
        }
        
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
    /// Procesa una nota especial en la primera hoja con formato morado claro y posición en columna F
    /// La nota se posiciona en la misma fila que el párrafo anterior (introducción)
    /// </summary>
    private static int ProcesarNotaPrimeraHoja(IXLWorksheet ws, SectionConfig section, int filaNota)
    {
        var text = section.Text ?? string.Empty;
        
        // La nota va en la misma fila que el párrafo anterior, columna F (columna 6) y se extiende hasta la columna I (columna 9)
        // Merge de F a I (4 columnas: F, G, H, I)
        var columnaInicio = 6; // Columna F
        var columnaFin = 12; // Columna L
        
        var cell = ws.Cell(filaNota, columnaInicio);
        cell.Value = text;
        ws.Range(filaNota, columnaInicio, filaNota, columnaFin).Merge();
        
        // Aplicar formato: fondo morado claro, bordes negros
        cell.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#E7E6F7")); // Morado claro
        cell.Style.Border.SetTopBorder(XLBorderStyleValues.Thin);
        cell.Style.Border.SetBottomBorder(XLBorderStyleValues.Thin);
        cell.Style.Border.SetLeftBorder(XLBorderStyleValues.Thin);
        cell.Style.Border.SetRightBorder(XLBorderStyleValues.Thin);
        cell.Style.Border.TopBorderColor = XLColor.Black;
        cell.Style.Border.BottomBorderColor = XLColor.Black;
        cell.Style.Border.LeftBorderColor = XLColor.Black;
        cell.Style.Border.RightBorderColor = XLColor.Black;
        
        cell.Style.Alignment.WrapText = true;
        cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        
        // Ajustar altura de la fila si es necesario
        var lineCount = text.Split('\n').Length;
        var estimatedHeight = Math.Max(30, lineCount * 15 + 10);
        if (ws.Row(filaNota).Height < estimatedHeight)
        {
            ws.Row(filaNota).Height = estimatedHeight;
        }
        
        // No avanzar la fila, retornar la misma para que el siguiente elemento continúe normalmente
        return filaNota;
    }

    /// <summary>
    /// Aplica formato de texto con prefijos especiales
    /// </summary>
    private static void AplicarFormatoTextoConPrefijos(IXLCell cell, string text)
    {
        var prefixesToFormat = PrefijosParaFormato;
        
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
    private static int ProcesarTabla(IXLWorksheet ws, SectionConfig section, int row, 
        (bool IsSecondSheet, bool IsThirdSheet, bool IsFirstSheet) contextoHoja)
    {
        // Para la tercera hoja, la tabla debe comenzar en la fila 6 y desde la columna B
        if (contextoHoja.IsThirdSheet)
        {
            row = 6;
        }
        
        var isFirstSheetTable = EsTablaPrimeraHoja(section, contextoHoja.IsFirstSheet);
        var headerRowStart = row;
        var columnaInicio = contextoHoja.IsThirdSheet ? 2 : 1; // Columna B para tercera hoja, A para las demás

        if (section.Headers != null && section.Headers.Count > 0)
        {
            ProcesarHeadersTabla(ws, section.Headers, row, isFirstSheetTable, contextoHoja, columnaInicio);
            row++;
        }

        if (section.Rows != null && section.Rows.Count > 0)
        {
            row = ProcesarFilasTabla(ws, section, row, contextoHoja, isFirstSheetTable, columnaInicio);
        }
        
        AplicarBordesHeaders(ws, section.Headers, headerRowStart, contextoHoja, columnaInicio);
        row = ProcesarFilasVacias(ws, section, row, contextoHoja, columnaInicio);
        
        return row;
    }

    /// <summary>
    /// Verifica si es la tabla de la primera hoja
    /// </summary>
    private static bool EsTablaPrimeraHoja(SectionConfig section, bool isFirstSheet)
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
    private static void ProcesarHeadersTabla(IXLWorksheet ws, List<string> headers, int row, 
        bool isFirstSheetTable, (bool IsSecondSheet, bool IsThirdSheet, bool IsFirstSheet) contextoHoja, int columnaInicio = 1)
    {
        for (int i = 0; i < headers.Count; i++)
        {
            var headerCell = ws.Cell(row, columnaInicio + i);
            headerCell.Value = headers[i];
            headerCell.Style.Font.Bold = true;
            
            if (isFirstSheetTable || contextoHoja.IsSecondSheet || contextoHoja.IsThirdSheet)
            {
                headerCell.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#00338D"));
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
    private static int ProcesarFilasTabla(IXLWorksheet ws, SectionConfig section, int row, 
        (bool IsSecondSheet, bool IsThirdSheet, bool IsFirstSheet) contextoHoja, bool isFirstSheetTable, int columnaInicio = 1)
    {
        var isZonificacionTable = EsTablaZonificacion(section, contextoHoja.IsSecondSheet);

        if (isZonificacionTable)
        {
            ProcesarTablaZonificacionConAgrupacion(ws, section.Rows!, row, section.Headers?.Count ?? 0, columnaInicio);
            return row + section.Rows!.Count;
        }

        return ProcesarFilasTablaNormal(ws, section.Rows!, row, contextoHoja, isFirstSheetTable, columnaInicio);
    }

    /// <summary>
    /// Verifica si es la tabla de zonificación
    /// </summary>
    private static bool EsTablaZonificacion(SectionConfig section, bool isSecondSheet)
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
    private static int ProcesarFilasTablaNormal(IXLWorksheet ws, List<List<string>> rows, int row,
        (bool IsSecondSheet, bool IsThirdSheet, bool IsFirstSheet) contextoHoja, bool isFirstSheetTable, int columnaInicio = 1)
    {
        var requiereBordes = contextoHoja.IsSecondSheet || contextoHoja.IsThirdSheet;
        foreach (var r in rows)
        {
            for (int i = 0; i < r.Count; i++)
            {
                var dataCell = ws.Cell(row, columnaInicio + i);
                dataCell.Value = r[i];

                AplicarFormatoCeldaTablaNormal(
                    dataCell,
                    isFirstSheetTable,
                    requiereBordes,
                    i == 0);
            }

            AjustarAlturaFilaTablaNormal(ws, row, isFirstSheetTable);
            
            row++;
        }
        
        return row;
    }

    private static void AplicarFormatoCeldaTablaNormal(
        IXLCell dataCell,
        bool esPrimeraHoja,
        bool requiereBordes,
        bool esPrimeraColumna)
    {
        if (esPrimeraHoja && esPrimeraColumna)
        {
            dataCell.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#B4C6E7"));
        }

        if (requiereBordes)
        {
            AplicarBordesCelda(dataCell);
        }

        if (esPrimeraHoja)
        {
            dataCell.Style.Alignment.WrapText = true;
            dataCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        }
    }

    private static void AjustarAlturaFilaTablaNormal(IXLWorksheet ws, int row, bool esPrimeraHoja)
    {
        if (esPrimeraHoja)
        {
            ws.Row(row).Height = 25;
        }
    }

    /// <summary>
    /// Aplica bordes a una celda
    /// </summary>
    private static void AplicarBordesCelda(IXLCell cell)
    {
        cell.Style.Border.SetTopBorder(XLBorderStyleValues.Thin);
        cell.Style.Border.SetBottomBorder(XLBorderStyleValues.Thin);
        cell.Style.Border.SetLeftBorder(XLBorderStyleValues.Thin);
        cell.Style.Border.SetRightBorder(XLBorderStyleValues.Thin);
    }

    /// <summary>
    /// Aplica bordes a los headers de una tabla
    /// </summary>
    private static void AplicarBordesHeaders(IXLWorksheet ws, List<string>? headers, int headerRowStart, 
        (bool IsSecondSheet, bool IsThirdSheet, bool IsFirstSheet) contextoHoja, int columnaInicio = 1)
    {
        if ((!contextoHoja.IsSecondSheet && !contextoHoja.IsThirdSheet) || headers == null || headers.Count == 0)
        {
            return;
        }

        for (int i = 0; i < headers.Count; i++)
        {
            AplicarBordesCelda(ws.Cell(headerRowStart, columnaInicio + i));
        }
    }

    /// <summary>
    /// Procesa las filas vacías de una tabla
    /// </summary>
    private static int ProcesarFilasVacias(IXLWorksheet ws, SectionConfig section, int row, 
        (bool IsSecondSheet, bool IsThirdSheet, bool IsFirstSheet) contextoHoja, int columnaInicio = 1)
    {
        if (!section.EmptyRows.HasValue || section.EmptyRows.Value <= 0)
        {
            return row;
        }

        var rowsToBorder = contextoHoja.IsThirdSheet ? Math.Min(10, section.EmptyRows.Value) : section.EmptyRows.Value;
        
        for (int emptyRow = 0; emptyRow < section.EmptyRows.Value; emptyRow++)
        {
            if (section.Headers == null) continue;
            
            for (int i = 0; i < section.Headers.Count; i++)
            {
                var emptyCell = ws.Cell(row, columnaInicio + i);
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
    private static int ProcesarEjemplo(IXLWorksheet ws, SectionConfig section, int row, bool isSecondSheet)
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
    private static void ProcesarHeadersEjemplo(IXLWorksheet ws, List<string> headers, int row, bool isSecondSheet)
    {
        for (int i = 0; i < headers.Count; i++)
        {
            var headerCell = ws.Cell(row, i + 1);
            headerCell.Value = headers[i];
            headerCell.Style.Font.Bold = true;
            
            if (isSecondSheet)
            {
                headerCell.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#00338D"));
                headerCell.Style.Font.FontColor = XLColor.White;
                AplicarBordesCelda(headerCell);
            }
        }
    }

    /// <summary>
    /// Procesa la fila de datos de un ejemplo
    /// </summary>
    private static void ProcesarFilaEjemplo(IXLWorksheet ws, List<string> rowData, int row, bool isSecondSheet)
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
    private static void ProcesarTablaZonificacionConAgrupacion(IXLWorksheet ws, List<List<string>> rows, int startRow, int columnCount, int columnaInicio = 1)
    {
        if (rows == null || rows.Count == 0 || columnCount == 0)
        {
            return;
        }

        EscribirFilasZonificacion(ws, rows, startRow, columnCount, columnaInicio);
        AplicarAgrupacionCeldas(ws, rows, startRow, columnCount, columnaInicio);
    }

    /// <summary>
    /// Escribe todas las filas de zonificación con formato
    /// </summary>
    private static void EscribirFilasZonificacion(IXLWorksheet ws, List<List<string>> rows, int startRow, int columnCount, int columnaInicio = 1)
    {
        int currentRow = startRow;
        foreach (var row in rows)
        {
            for (int col = 0; col < row.Count && col < columnCount; col++)
            {
                var cell = ws.Cell(currentRow, columnaInicio + col);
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
    private static void AplicarAgrupacionCeldas(IXLWorksheet ws, List<List<string>> rows, int startRow, int columnCount, int columnaInicio = 1)
    {
        for (int nivel = 0; nivel < columnCount; nivel += 2)
        {
            if (nivel + 1 >= columnCount) break;
            
            AgruparNivel(ws, rows, startRow, nivel, columnaInicio);
        }
    }

    /// <summary>
    /// Agrupa las celdas de un nivel específico
    /// </summary>
    private static void AgruparNivel(IXLWorksheet ws, List<List<string>> rows, int startRow, int nivel, int columnaInicio = 1)
    {
        int inicioGrupo = startRow;
        
        for (int fila = 0; fila < rows.Count; fila++)
        {
            if (fila >= rows.Count || nivel >= rows[fila].Count) continue;
            
            if (DetectarCambioGrupo(rows, fila, nivel) && fila > 0)
            {
                int finGrupo = startRow + fila - 1;
                if (finGrupo >= inicioGrupo)
                {
                    AplicarMergeCelda(ws, inicioGrupo, finGrupo, nivel, columnaInicio);
                }
                inicioGrupo = startRow + fila;
            }
        }
        
        AplicarMergeUltimoGrupo(ws, rows, startRow, inicioGrupo, nivel, columnaInicio);
    }

    /// <summary>
    /// Detecta si hay un cambio de grupo comparando con la fila anterior
    /// </summary>
    private static bool DetectarCambioGrupo(List<List<string>> rows, int fila, int nivel)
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
    private static void AplicarMergeUltimoGrupo(IXLWorksheet ws, List<List<string>> rows, int startRow, int inicioGrupo, int nivel, int columnaInicio = 1)
    {
        if (rows.Count == 0) return;
        
        int finGrupo = startRow + rows.Count - 1;
        if (finGrupo >= inicioGrupo)
        {
            AplicarMergeCelda(ws, inicioGrupo, finGrupo, nivel, columnaInicio);
        }
    }

    /// <summary>
    /// Construye una clave jerárquica concatenando todos los valores de niveles superiores al nivel actual
    /// </summary>
    private static string ConstruirClaveJerarquica(List<string> fila, int nivelMaximo)
    {
        var clave = new System.Text.StringBuilder();
        for (int i = 0; i < nivelMaximo && i < fila.Count; i++)
        {
            clave.Append(fila[i] ?? string.Empty);
            clave.Append('|');
        }
        return clave.ToString();
    }

    /// <summary>
    /// Aplica merge a las celdas COD y NOMBRE de un nivel específico
    /// </summary>
    private static void AplicarMergeCelda(IXLWorksheet ws, int inicioFila, int finFila, int nivel, int columnaInicio = 1)
    {
        // Merge de COD (columna nivel + columnaInicio porque Excel es 1-based)
        var columnaCod = columnaInicio + nivel;
        ws.Range(inicioFila, columnaCod, finFila, columnaCod).Merge();
        var cellCod = ws.Cell(inicioFila, columnaCod);
        cellCod.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        cellCod.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        
        // Merge de NOMBRE (columna nivel + columnaInicio + 1)
        var columnaNombre = columnaInicio + nivel + 1;
        ws.Range(inicioFila, columnaNombre, finFila, columnaNombre).Merge();
        var cellNombre = ws.Cell(inicioFila, columnaNombre);
        cellNombre.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        cellNombre.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
    }
}

