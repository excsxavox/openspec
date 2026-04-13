using System.Globalization;
using ClosedXML.Excel;
using Reportes.Aplicacion.Contratos;

namespace Reportes.Infraestructura.Exportacion.Excel;

/// <summary>
/// Construye la tabla del detalle internacional: columnas fijas, bloques por grupo de producto del catálogo y totales.
/// </summary>
internal static class DetalleIncentivosPuntosExcelBuilder
{
    private const string FORMATO_ENTERO = "#,##0";
    private const string FORMATO_DECIMAL = "#,##0.##";
    private const string ETIQUETA_IDENTIFICACION = "Identificación";
    private const string ETIQUETA_NOMBRE = "Nombre";
    private const string ETIQUETA_PERFIL = "Perfil";
    private const string ETIQUETA_CODIGO_AGENTE = "Código agente";
    private const string ETIQUETA_AGENCIA = "Agencia";
    private const string ETIQUETA_VENTAS_MES_ACTUAL_COBRADAS = "Ventas mes actual cobradas";
    private const string ETIQUETA_VENTAS_MESES_ANTERIORES_COBRADAS = "Ventas meses anteriores cobradas";
    private const string ETIQUETA_SUB_TOTAL_COBROS = "Sub total cobros";
    private const string ETIQUETA_VENTAS_COBRADAS_Y_DIGITALIZADAS = "Ventas cobradas y digitalizadas";
    private const string ETIQUETA_TOTAL_PUNTOS_GANADOS_DIGITALIZADOS = "Total Puntos Ganados Digitalizados";
    private const string ETIQUETA_CUMPLIMIENTO_ESTANDAR_DIGITALIZADOS = "Cumplimiento Estándar Digitalizados";
    private const string ETIQUETA_INCENTIVOS_MONETARIOS = "Incentivos Monetarios";
    private const int CANTIDAD_COLUMNAS_FIJAS = 5;
    private const int SUBCOLUMNAS_POR_GRUPO = 5;
    private const int CANTIDAD_COLUMNAS_TOTALES = 3;
    private const double ANCHO_COLUMNA_FIJA = 20;
    private const double ANCHO_SUBCOLUMNA_METRICA = 14;
    private const double ANCHO_TOTAL = 16;

    private static readonly XLColor ColorAzulCabeceraFija = XLColor.FromHtml("#00338D");
    private static readonly XLColor ColorBlanco = XLColor.White;

    private static readonly string[] ColoresCabeceraGrupoHex =
    {
        "#00B0B9",
        "#F4A261",
        "#7B68EE",
        "#A8A8A8",
        "#2E8B57",
        "#CD853F"
    };

    /// <summary>Número mínimo de columnas de ancho para fusionar cabecera corporativa.</summary>
    public const int NumeroColumnasAnchoCabeceraMinimo = 7;

    /// <summary>
    /// Calcula columnas del cuerpo para alinear la cabecera corporativa del <see cref="ExcelReporteBuilder"/>.
    /// </summary>
    public static int CalcularNumeroColumnasAnchoCabecera(int cantidadGruposCatalogo) =>
        Math.Max(
            NumeroColumnasAnchoCabeceraMinimo,
            CANTIDAD_COLUMNAS_FIJAS + (cantidadGruposCatalogo * SUBCOLUMNAS_POR_GRUPO) + CANTIDAD_COLUMNAS_TOTALES);

    /// <summary>
    /// Escribe dos o tres filas de encabezados (según existan secciones de gerente) y el cuerpo numérico.
    /// </summary>
    /// <returns>Última fila 1-based escrita.</returns>
    public static int EscribirTabla(
        IXLWorksheet hoja,
        int filaInicio,
        int columnaInicio,
        IReadOnlyList<ColumnaGrupoCatalogoPuntos> columnasGrupo,
        IReadOnlyList<FilaExportacionDetalleIncentivosPuntos> filas)
    {
        var encabezadoTriple = TieneEncabezadoTripleSeccion(columnasGrupo);
        var filaActual = EscribirEncabezados(hoja, filaInicio, columnaInicio, columnasGrupo, encabezadoTriple);
        var ultimaFila = EscribirFilasDatos(hoja, filaActual, columnaInicio, columnasGrupo, filas);
        var ultimaColumna = columnaInicio + CANTIDAD_COLUMNAS_FIJAS + (columnasGrupo.Count * SUBCOLUMNAS_POR_GRUPO) +
            CANTIDAD_COLUMNAS_TOTALES - 1;
        AplicarBordesNegrosRangoTabla(hoja, filaInicio, columnaInicio, ultimaFila, ultimaColumna);
        return ultimaFila;
    }

    private static bool TieneEncabezadoTripleSeccion(IReadOnlyList<ColumnaGrupoCatalogoPuntos> columnasGrupo) =>
        columnasGrupo.Any(c => !string.IsNullOrWhiteSpace(c.TituloSeccionExportacion));

    private static int ContarFilasEncabezado(bool encabezadoTriple) => encabezadoTriple ? 3 : 2;

    private static int EscribirEncabezados(
        IXLWorksheet ws,
        int fila,
        int columnaInicio,
        IReadOnlyList<ColumnaGrupoCatalogoPuntos> columnasGrupo,
        bool encabezadoTriple)
    {
        var filasEnc = ContarFilasEncabezado(encabezadoTriple);
        var filaSeccion = fila;
        var filaProducto = encabezadoTriple ? fila + 1 : fila;
        var filaSub = encabezadoTriple ? fila + 2 : fila + 1;
        var col = columnaInicio;

        var etiquetasFijas = new[]
        {
            ETIQUETA_IDENTIFICACION,
            ETIQUETA_NOMBRE,
            ETIQUETA_PERFIL,
            ETIQUETA_CODIGO_AGENTE,
            ETIQUETA_AGENCIA
        };

        foreach (var etiqueta in etiquetasFijas)
        {
            var rango = ws.Range(fila, col, fila + filasEnc - 1, col);
            rango.Merge();
            var c = ws.Cell(fila, col);
            c.Value = etiqueta;
            AplicarEstiloCabeceraFija(c);
            col++;
        }

        if (encabezadoTriple)
            EscribirFilaSeccionesGerente(ws, filaSeccion, col, columnasGrupo);

        var indiceColor = 0;
        for (var i = 0; i < columnasGrupo.Count; i++)
        {
            var colorGrupo = XLColor.FromHtml(ColoresCabeceraGrupoHex[indiceColor % ColoresCabeceraGrupoHex.Length]);
            indiceColor++;
            var baseCol = col;
            var rangoTitulo = ws.Range(filaProducto, baseCol, filaProducto, baseCol + SUBCOLUMNAS_POR_GRUPO - 1);
            rangoTitulo.Merge();
            var celdaTitulo = ws.Cell(filaProducto, baseCol);
            celdaTitulo.Value = columnasGrupo[i].TituloGrupo;
            AplicarEstiloCabeceraGrupoDinamico(celdaTitulo, colorGrupo);

            var etiquetaPuntos = FormatearEtiquetaSubcolumnaPuntos(columnasGrupo[i].MultiplicadorPuntosParaEtiqueta);
            var subEtiquetas = new[]
            {
                ETIQUETA_VENTAS_MES_ACTUAL_COBRADAS,
                ETIQUETA_VENTAS_MESES_ANTERIORES_COBRADAS,
                ETIQUETA_SUB_TOTAL_COBROS,
                ETIQUETA_VENTAS_COBRADAS_Y_DIGITALIZADAS,
                etiquetaPuntos
            };
            for (var s = 0; s < SUBCOLUMNAS_POR_GRUPO; s++)
            {
                var cSub = ws.Cell(filaSub, baseCol + s);
                cSub.Value = subEtiquetas[s];
                AplicarEstiloSubcabeceraGrupo(cSub, colorGrupo);
            }

            col += SUBCOLUMNAS_POR_GRUPO;
        }

        var rangoTotalDig = ws.Range(fila, col, fila + filasEnc - 1, col);
        rangoTotalDig.Merge();
        var cTotDig = ws.Cell(fila, col);
        cTotDig.Value = ETIQUETA_TOTAL_PUNTOS_GANADOS_DIGITALIZADOS;
        AplicarEstiloCabeceraFija(cTotDig);
        col++;

        var rangoCump = ws.Range(fila, col, fila + filasEnc - 1, col);
        rangoCump.Merge();
        var cCump = ws.Cell(fila, col);
        cCump.Value = ETIQUETA_CUMPLIMIENTO_ESTANDAR_DIGITALIZADOS;
        AplicarEstiloCabeceraFija(cCump);
        col++;

        var rangoInc = ws.Range(fila, col, fila + filasEnc - 1, col);
        rangoInc.Merge();
        var cInc = ws.Cell(fila, col);
        cInc.Value = ETIQUETA_INCENTIVOS_MONETARIOS;
        AplicarEstiloCabeceraFija(cInc);

        ws.Row(filaProducto).Height = 22;
        ws.Row(filaSub).Height = 36;
        if (encabezadoTriple)
            ws.Row(filaSeccion).Height = 22;
        ws.Row(filaSub).Style.Alignment.WrapText = true;

        return filaSub + 1;
    }

    private static void EscribirFilaSeccionesGerente(
        IXLWorksheet ws,
        int filaSeccion,
        int columnaInicioGrupos,
        IReadOnlyList<ColumnaGrupoCatalogoPuntos> columnasGrupo)
    {
        if (columnasGrupo.Count == 0)
            return;

        var inicioBloque = 0;
        for (var i = 1; i <= columnasGrupo.Count; i++)
        {
            var cortar = i == columnasGrupo.Count ||
                !string.Equals(
                    columnasGrupo[i].TituloSeccionExportacion,
                    columnasGrupo[i - 1].TituloSeccionExportacion,
                    StringComparison.Ordinal);
            if (!cortar)
                continue;

            var fin = i - 1;
            var colIni = columnaInicioGrupos + (inicioBloque * SUBCOLUMNAS_POR_GRUPO);
            var anchoCols = (fin - inicioBloque + 1) * SUBCOLUMNAS_POR_GRUPO;
            var titulo = columnasGrupo[inicioBloque].TituloSeccionExportacion ?? string.Empty;
            var rango = ws.Range(filaSeccion, colIni, filaSeccion, colIni + anchoCols - 1);
            rango.Merge();
            var c = ws.Cell(filaSeccion, colIni);
            c.Value = titulo.ToUpperInvariant();
            AplicarEstiloCabeceraGrupoDinamico(c, XLColor.FromHtml("#00338D"));
            inicioBloque = i;
        }
    }

    private static string FormatearEtiquetaSubcolumnaPuntos(int multiplicador) =>
        string.Format(CultureInfo.InvariantCulture, "Puntos (x{0} pt)", multiplicador);

    internal static int CalcularPuntosComoDigitalizadasPorMultiplicador(int ventasCobradasYDigitalizadas, int multiplicador)
    {
        var m = multiplicador < 1 ? 1 : multiplicador;
        var producto = (long)ventasCobradasYDigitalizadas * m;
        return producto > int.MaxValue ? int.MaxValue : (int)producto;
    }

    internal static int SumarPuntosDigitalizadosPorFilaDesdeGrupos(
        IReadOnlyList<ColumnaGrupoCatalogoPuntos> columnasGrupo,
        IReadOnlyList<MetricasGrupoProductoDetalleExportacion> metricasPorGrupo)
    {
        long suma = 0;
        var n = Math.Min(columnasGrupo.Count, metricasPorGrupo.Count);
        for (var i = 0; i < n; i++)
        {
            suma += CalcularPuntosComoDigitalizadasPorMultiplicador(
                metricasPorGrupo[i].VentasCobradasYDigitalizadas,
                columnasGrupo[i].MultiplicadorPuntosParaEtiqueta);
        }

        return suma > int.MaxValue ? int.MaxValue : (int)suma;
    }

    private static int EscribirFilasDatos(
        IXLWorksheet ws,
        int fila,
        int columnaInicio,
        IReadOnlyList<ColumnaGrupoCatalogoPuntos> columnasGrupo,
        IReadOnlyList<FilaExportacionDetalleIncentivosPuntos> filas)
    {
        foreach (var fp in filas)
        {
            var col = columnaInicio;
            EscribirCeldaTexto(ws, fila, col++, fp.Identificacion, ColorBlanco);
            EscribirCeldaTexto(ws, fila, col++, fp.Nombre, ColorBlanco);
            EscribirCeldaTexto(ws, fila, col++, fp.Cargo, ColorBlanco);
            EscribirCeldaTexto(ws, fila, col++, fp.CodigoAgente, ColorBlanco);
            EscribirCeldaTexto(ws, fila, col++, fp.Ubicacion, ColorBlanco);

            for (var g = 0; g < columnasGrupo.Count; g++)
            {
                var m = g < fp.MetricasPorGrupoOrdenadas.Count
                    ? fp.MetricasPorGrupoOrdenadas[g]
                    : default;
                EscribirCeldaEntero(ws, fila, col++, m.VentasMesActualCobradas, ColorBlanco);
                EscribirCeldaEntero(ws, fila, col++, m.VentasMesesAnterioresCobradas, ColorBlanco);
                EscribirCeldaEntero(ws, fila, col++, m.SubTotalCobrosVentas, ColorBlanco);
                EscribirCeldaEntero(ws, fila, col++, m.VentasCobradasYDigitalizadas, ColorBlanco);
                var mult = columnasGrupo[g].MultiplicadorPuntosParaEtiqueta;
                var puntosDesdeDigitalizadas = CalcularPuntosComoDigitalizadasPorMultiplicador(
                    m.VentasCobradasYDigitalizadas,
                    mult);
                EscribirCeldaEntero(ws, fila, col++, puntosDesdeDigitalizadas, ColorBlanco);
            }

            EscribirCeldaEntero(ws, fila, col++, fp.TotalPuntosGanadosDigitalizados, ColorBlanco, negrita: true);
            EscribirCeldaTexto(ws, fila, col++, fp.TextoCumplimientoEstandarDigitalizados, ColorBlanco, negrita: true);
            EscribirCeldaDecimal(ws, fila, col, fp.IncentivosMonetarios, ColorBlanco, negrita: true);
            fila++;
        }

        AjustarAnchos(ws, columnaInicio, columnasGrupo.Count);
        return fila - 1;
    }

    private static void AjustarAnchos(IXLWorksheet ws, int columnaInicio, int cantidadGrupos)
    {
        var ultima = columnaInicio + CANTIDAD_COLUMNAS_FIJAS + (cantidadGrupos * SUBCOLUMNAS_POR_GRUPO) +
            CANTIDAD_COLUMNAS_TOTALES - 1;
        for (var col = columnaInicio; col <= ultima; col++)
        {
            if (col < columnaInicio + CANTIDAD_COLUMNAS_FIJAS)
                ws.Column(col).Width = ANCHO_COLUMNA_FIJA;
            else if (col <= ultima - CANTIDAD_COLUMNAS_TOTALES)
                ws.Column(col).Width = ANCHO_SUBCOLUMNA_METRICA;
            else
                ws.Column(col).Width = ANCHO_TOTAL;
        }
    }

    private static void AplicarEstiloCabeceraFija(IXLCell c)
    {
        c.Style.Font.Bold = true;
        c.Style.Fill.BackgroundColor = ColorAzulCabeceraFija;
        c.Style.Font.FontColor = ColorBlanco;
        c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        c.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        c.Style.Alignment.WrapText = true;
    }

    private static void AplicarEstiloCabeceraGrupoDinamico(IXLCell c, XLColor fondo)
    {
        c.Style.Font.Bold = true;
        c.Style.Fill.BackgroundColor = fondo;
        c.Style.Font.FontColor = ColorBlanco;
        c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        c.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        c.Style.Alignment.WrapText = true;
    }

    private static void AplicarEstiloSubcabeceraGrupo(IXLCell c, XLColor fondo)
    {
        c.Style.Font.Bold = true;
        c.Style.Fill.BackgroundColor = fondo;
        c.Style.Font.FontColor = ColorBlanco;
        c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        c.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        c.Style.Alignment.WrapText = true;
        c.Style.Font.FontSize = 9;
    }

    private static void EscribirCeldaTexto(IXLWorksheet ws, int fila, int col, string? texto, XLColor fondo, bool negrita = false)
    {
        var c = ws.Cell(fila, col);
        c.Value = texto ?? string.Empty;
        c.Style.Fill.BackgroundColor = fondo;
        c.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        c.Style.Alignment.WrapText = true;
        if (negrita)
            c.Style.Font.Bold = true;
    }

    private static void EscribirCeldaEntero(IXLWorksheet ws, int fila, int col, int valor, XLColor fondo, bool negrita = false)
    {
        var c = ws.Cell(fila, col);
        c.Value = valor;
        c.Style.NumberFormat.Format = FORMATO_ENTERO;
        c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        c.Style.Fill.BackgroundColor = fondo;
        if (negrita)
            c.Style.Font.Bold = true;
    }

    private static void EscribirCeldaDecimal(IXLWorksheet ws, int fila, int col, decimal valor, XLColor fondo, bool negrita = false)
    {
        var c = ws.Cell(fila, col);
        c.Value = valor;
        c.Style.NumberFormat.Format = FORMATO_DECIMAL;
        c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        c.Style.Fill.BackgroundColor = fondo;
        if (negrita)
            c.Style.Font.Bold = true;
    }

    private static void AplicarBordesNegrosRangoTabla(
        IXLWorksheet ws,
        int filaInicio,
        int columnaInicio,
        int filaFin,
        int columnaFin)
    {
        if (filaFin < filaInicio || columnaFin < columnaInicio)
            return;
        var rango = ws.Range(filaInicio, columnaInicio, filaFin, columnaFin);
        rango.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        rango.Style.Border.InsideBorderColor = XLColor.Black;
        rango.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        rango.Style.Border.OutsideBorderColor = XLColor.Black;
    }
}
