using ClosedXML.Excel;
using SaludSa.ExcelReportes;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Genera un Excel de dos hojas para el flujo ejecutivo de incentivos por agencia (resumen mensual y tabla por agencia).
/// </summary>
public sealed class ExportarIncentivosPorAgenciaFlujoEjecutivoExcelServicio
    : IExportarIncentivosPorAgenciaFlujoEjecutivoExcelServicio
{
    private const string NombreHojaResumenMensual = "Resumen mensual";
    private const string NombreHojaVentasPorAgencia = "Ventas por agencia";
    private const string TituloHojaResumen = "Incentivos por agencia — resumen mensual";
    private const string TituloHojaDetalle = "Incentivos por agencia — ventas por agencia";
    private const string EncabezadoMes = "MES";
    private const string EncabezadoNumeroEjecutivos = "N° EJECUTIVOS";
    private const string EncabezadoMetaPeriodo = "META PERÍODO";
    private const string EncabezadoVentasPeriodo = "VENTAS PERÍODO";
    private const string EncabezadoPuntosCobrados = "PUNTOS COBRADOS EN EL PERÍODO";
    private const string EncabezadoPuntosDigitalizados = "PUNTOS DIGITALIZADOS DEL PERÍODO";
    private const string EncabezadoCumplimiento = "CUMPLIMIENTO";
    private const string EncabezadoMesContexto = "MES (tabla resumen)";
    private const string EncabezadoCodigoAgencia = "CÓDIGO AGENCIA";
    private const string EncabezadoNombreAgencia = "AGENCIA";
    private const string PrefijoEncabezadoVendedoresMes = "N° VENDEDORES ";
    private const string EncabezadoMetaAgencia = "META AGENCIA EN EL PERÍODO";
    private const string EncabezadoVentasAgencia = "VENTAS AGENCIA EN EL PERÍODO";
    private const string EncabezadoPuntosCobradosAgencia = "PUNTOS COBRADOS EN EL PERÍODO";
    private const string EncabezadoPuntosNoDigitalizados = "PUNTOS NO DIGITALIZADOS EN EL PERÍODO";
    private const string EncabezadoCumplimientoAgencia = "CUMPLIMIENTO";
    private const string FuenteRoboto = "Roboto";
    private const string FuenteCalibri = "Calibri";
    private const int FilaInicioTitulo = 2;
    private const string FormatoDecimal = "#,##0.00";

    private static readonly XLColor ColorAzulOscuro = XLColor.FromHtml("#0073cf");
    private static readonly XLColor ColorCabeceraReporte = XLColor.FromHtml("#00338D");
    private static readonly XLColor ColorBlanco = XLColor.White;

    /// <inheritdoc />
    public Task<Stream> GenerarExcelFlujoEjecutivoAsync(
        IReadOnlyList<FilaTablaIncentivosPorAgenciaDto> filas,
        IReadOnlyDictionary<string, string>? filtrosAplicados = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var columnasMeses = ObtenerColumnasMesesOrdenadas(filas);
        using var workbook = new XLWorkbook();

        var hojaResumen = workbook.Worksheets.Add(NombreHojaResumenMensual);
        hojaResumen.ShowGridLines = false;
        EscribirHojaConTabla(
            hojaResumen,
            TituloHojaResumen,
            filtrosAplicados,
            EncabezadosResumenMensual(),
            filas,
            EscribirFilaResumenMensual,
            ExcelEstilosReportesHelper.ColumnaInicioContenido + 6);

        var hojaAgencias = workbook.Worksheets.Add(NombreHojaVentasPorAgencia);
        hojaAgencias.ShowGridLines = false;
        var encabezadosDetalle = EncabezadosVentasPorAgencia(columnasMeses);
        EscribirHojaDetalleAgencias(hojaAgencias, filtrosAplicados, encabezadosDetalle, filas, columnasMeses);

        foreach (var ws in workbook.Worksheets)
        {
            ws.Columns().AdjustToContents();
        }

        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        return Task.FromResult<Stream>(stream);
    }

    private static List<(DateTime PrimerDia, string Etiqueta)> ObtenerColumnasMesesOrdenadas(
        IReadOnlyList<FilaTablaIncentivosPorAgenciaDto> filas)
    {
        var porDia = new SortedDictionary<DateTime, string>();
        foreach (var fila in filas)
        {
            if (fila.EsFilaTotales || fila.Ventas == null)
            {
                continue;
            }

            foreach (var linea in fila.Ventas)
            {
                if (!string.Equals(linea.Tipo, IncentivosPorAgenciaVentasMesTipoConstantes.Ejecutivo, StringComparison.OrdinalIgnoreCase)
                    || linea.ResumenAgencia == null)
                {
                    continue;
                }

                foreach (var elemento in linea.ResumenAgencia.NumeroEjecutivosPorMes)
                {
                    var dia = elemento.PrimerDiaMes.Date;
                    porDia[dia] = elemento.EtiquetaMes;
                }
            }
        }

        var resultado = new List<(DateTime PrimerDia, string Etiqueta)>(porDia.Count);
        foreach (var kv in porDia)
        {
            resultado.Add((kv.Key, kv.Value));
        }

        return resultado;
    }

    private static string[] EncabezadosResumenMensual() =>
    [
        EncabezadoMes,
        EncabezadoNumeroEjecutivos,
        EncabezadoMetaPeriodo,
        EncabezadoVentasPeriodo,
        EncabezadoPuntosCobrados,
        EncabezadoPuntosDigitalizados,
        EncabezadoCumplimiento
    ];

    private static string[] EncabezadosVentasPorAgencia(List<(DateTime PrimerDia, string Etiqueta)> columnasMeses)
    {
        var lista = new List<string>
        {
            EncabezadoMesContexto,
            EncabezadoCodigoAgencia,
            EncabezadoNombreAgencia
        };

        foreach (var (_, etiqueta) in columnasMeses)
        {
            lista.Add(PrefijoEncabezadoVendedoresMes + etiqueta);
        }

        lista.Add(EncabezadoMetaAgencia);
        lista.Add(EncabezadoVentasAgencia);
        lista.Add(EncabezadoPuntosCobradosAgencia);
        lista.Add(EncabezadoPuntosNoDigitalizados);
        lista.Add(EncabezadoCumplimientoAgencia);
        return lista.ToArray();
    }

    private static void EscribirHojaConTabla(
        IXLWorksheet worksheet,
        string titulo,
        IReadOnlyDictionary<string, string>? filtros,
        string[] encabezados,
        IReadOnlyList<FilaTablaIncentivosPorAgenciaDto> filas,
        Action<IXLWorksheet, int, FilaTablaIncentivosPorAgenciaDto> escribirFila,
        int ultimaColumna)
    {
        var fila = EscribirTitulo(worksheet, titulo, ultimaColumna);
        var filaCabeceraFin = fila - 1;
        if (filtros is { Count: > 0 })
        {
            filaCabeceraFin = ExcelEstilosReportesHelper.AgregarFiltrosAplicados(worksheet, fila, filtros, ultimaColumna);
            fila = filaCabeceraFin + 2;
        }

        worksheet.Row(fila).Height = 10;
        fila++;
        var filaEncabezados = fila;
        AgregarEncabezados(worksheet, filaEncabezados, encabezados);
        worksheet.Row(filaEncabezados).Height = 20;
        fila++;

        var ultimaFilaDatos = filaEncabezados;
        foreach (var item in filas)
        {
            escribirFila(worksheet, fila, item);
            AplicarBordesFila(worksheet, fila, encabezados.Length);
            ultimaFilaDatos = fila;
            fila++;
        }

        if (FilaInicioTitulo <= filaCabeceraFin)
        {
            ExcelEstilosReportesHelper.AplicarBordeHeader(worksheet, FilaInicioTitulo, filaCabeceraFin, ultimaColumna);
        }

        if (filas.Count > 0)
        {
            var rango = worksheet.Range(
                filaEncabezados,
                ExcelEstilosReportesHelper.ColumnaInicioContenido,
                ultimaFilaDatos,
                ultimaColumna);
            rango.SetAutoFilter();
        }
    }

    private static void EscribirHojaDetalleAgencias(
        IXLWorksheet worksheet,
        IReadOnlyDictionary<string, string>? filtros,
        string[] encabezados,
        IReadOnlyList<FilaTablaIncentivosPorAgenciaDto> filas,
        List<(DateTime PrimerDia, string Etiqueta)> columnasMeses)
    {
        var ultimaColumna = ExcelEstilosReportesHelper.ColumnaInicioContenido + encabezados.Length - 1;
        var fila = EscribirTitulo(worksheet, TituloHojaDetalle, ultimaColumna);
        var filaCabeceraFin = fila - 1;
        if (filtros is { Count: > 0 })
        {
            filaCabeceraFin = ExcelEstilosReportesHelper.AgregarFiltrosAplicados(worksheet, fila, filtros, ultimaColumna);
            fila = filaCabeceraFin + 2;
        }

        worksheet.Row(fila).Height = 10;
        fila++;
        var filaEncabezados = fila;
        AgregarEncabezados(worksheet, filaEncabezados, encabezados);
        worksheet.Row(filaEncabezados).Height = 20;
        fila++;

        var ultimaFilaDatos = filaEncabezados;
        foreach (var filaMes in filas)
        {
            if (filaMes.EsFilaTotales || filaMes.Ventas == null)
            {
                continue;
            }

            foreach (var linea in filaMes.Ventas)
            {
                if (!string.Equals(linea.Tipo, IncentivosPorAgenciaVentasMesTipoConstantes.Ejecutivo, StringComparison.OrdinalIgnoreCase)
                    || linea.ResumenAgencia == null)
                {
                    continue;
                }

                EscribirFilaDetalleAgencia(worksheet, fila, filaMes.Mes, linea.ResumenAgencia, columnasMeses);
                AplicarBordesFila(worksheet, fila, encabezados.Length);
                ultimaFilaDatos = fila;
                fila++;
            }
        }

        if (FilaInicioTitulo <= filaCabeceraFin)
        {
            ExcelEstilosReportesHelper.AplicarBordeHeader(worksheet, FilaInicioTitulo, filaCabeceraFin, ultimaColumna);
        }

        if (ultimaFilaDatos > filaEncabezados)
        {
            var rango = worksheet.Range(
                filaEncabezados,
                ExcelEstilosReportesHelper.ColumnaInicioContenido,
                ultimaFilaDatos,
                ultimaColumna);
            rango.SetAutoFilter();
        }
    }

    private static int EscribirTitulo(IXLWorksheet worksheet, string titulo, int ultimaColumna)
    {
        var celda = worksheet.Cell(FilaInicioTitulo, ExcelEstilosReportesHelper.ColumnaInicioContenido);
        celda.Value = titulo;
        celda.Style.Font.FontName = FuenteRoboto;
        celda.Style.Font.FontSize = 18;
        celda.Style.Font.Bold = true;
        celda.Style.Font.FontColor = ColorCabeceraReporte;
        celda.Style.Fill.BackgroundColor = ColorBlanco;
        celda.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        celda.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        worksheet.Row(FilaInicioTitulo).Height = 30;
        worksheet.Range(FilaInicioTitulo, ExcelEstilosReportesHelper.ColumnaInicioContenido, FilaInicioTitulo, ultimaColumna)
            .Merge();
        return FilaInicioTitulo + 1;
    }

    private static void AgregarEncabezados(IXLWorksheet worksheet, int fila, string[] encabezados)
    {
        for (var i = 0; i < encabezados.Length; i++)
        {
            var col = ExcelEstilosReportesHelper.ColumnaInicioContenido + i;
            var cell = worksheet.Cell(fila, col);
            cell.Value = encabezados[i];
            cell.Style.Font.FontName = FuenteCalibri;
            cell.Style.Font.FontSize = 11;
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = ColorBlanco;
            cell.Style.Fill.BackgroundColor = ColorAzulOscuro;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Border.TopBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.RightBorder = XLBorderStyleValues.Thin;
        }
    }

    private static void EscribirFilaResumenMensual(IXLWorksheet worksheet, int fila, FilaTablaIncentivosPorAgenciaDto dto)
    {
        var c0 = ExcelEstilosReportesHelper.ColumnaInicioContenido;
        worksheet.Cell(fila, c0).Value = dto.Mes;
        worksheet.Cell(fila, c0 + 1).Value = dto.NumeroEjecutivos;
        EscribirDecimal(worksheet, fila, c0 + 2, dto.MetaPeriodo);
        EscribirDecimal(worksheet, fila, c0 + 3, dto.VentasPeriodo);
        EscribirDecimal(worksheet, fila, c0 + 4, dto.PuntosCobradosPeriodo);
        EscribirDecimal(worksheet, fila, c0 + 5, dto.PuntosDigitalizadosPeriodo);
        worksheet.Cell(fila, c0 + 6).Value = dto.Cumplimiento;
    }

    private static void EscribirFilaDetalleAgencia(
        IXLWorksheet worksheet,
        int fila,
        string mesTablaResumen,
        IncentivoResumenAgenciaMesDto resumen,
        List<(DateTime PrimerDia, string Etiqueta)> columnasMeses)
    {
        var c0 = ExcelEstilosReportesHelper.ColumnaInicioContenido;
        var col = c0;
        worksheet.Cell(fila, col++).Value = mesTablaResumen;
        worksheet.Cell(fila, col++).Value = resumen.CodigoAgencia ?? string.Empty;
        worksheet.Cell(fila, col++).Value = resumen.NombreAgencia ?? string.Empty;

        var mapaEjecutivosPorMes = resumen.NumeroEjecutivosPorMes
            .ToDictionary(e => e.PrimerDiaMes.Date, e => e.NumeroEjecutivos);
        foreach (var (primerDia, _) in columnasMeses)
        {
            var valor = mapaEjecutivosPorMes.TryGetValue(primerDia, out var n) ? n : 0;
            worksheet.Cell(fila, col++).Value = valor;
        }

        EscribirDecimal(worksheet, fila, col++, resumen.MetaPeriodo);
        EscribirDecimal(worksheet, fila, col++, resumen.VentasPeriodo);
        EscribirDecimal(worksheet, fila, col++, resumen.PuntosCobradosPeriodo);
        EscribirDecimal(worksheet, fila, col++, resumen.PuntosNoDigitalizadosPeriodo);
        worksheet.Cell(fila, col).Value = resumen.Cumplimiento;
    }

    private static void EscribirDecimal(IXLWorksheet worksheet, int fila, int col, decimal valor)
    {
        var cell = worksheet.Cell(fila, col);
        cell.Value = valor;
        cell.Style.NumberFormat.Format = FormatoDecimal;
    }

    private static void AplicarBordesFila(IXLWorksheet worksheet, int fila, int cantidadColumnas)
    {
        for (var i = 0; i < cantidadColumnas; i++)
        {
            var col = ExcelEstilosReportesHelper.ColumnaInicioContenido + i;
            var celda = worksheet.Cell(fila, col);
            celda.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            celda.Style.Border.OutsideBorderColor = XLColor.Black;
        }
    }
}
