using System.Text.Json;
using ClosedXML.Excel;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Exportacion.Excel;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Utilities;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Genera en Reportes el Excel de incentivos por agencia (flujo ejecutivo) con información enviada por Ventas.
/// </summary>
public sealed class ExportarIncentivosPorAgenciaFlujoEjecutivoDesdeVentasServicio
{
    private const string NombreHojaResumenMensual = "Resumen mensual";
    private const string NombreHojaVentasPorAgencia = "Ventas por agencia";
    private const string TituloHojaResumen = "Incentivos por agencia - resumen mensual";
    private const string TituloHojaDetalle = "Incentivos por agencia - ventas por agencia";
    private const string EncabezadoMes = "MES";
    private const string EncabezadoNumeroEjecutivos = "N° EJECUTIVOS";
    private const string EncabezadoMetaPeriodo = "META PERIODO";
    private const string EncabezadoVentasPeriodo = "VENTAS PERIODO";
    private const string EncabezadoPuntosCobrados = "PUNTOS COBRADOS EN EL PERIODO";
    private const string EncabezadoPuntosDigitalizados = "PUNTOS DIGITALIZADOS DEL PERIODO";
    private const string EncabezadoCumplimiento = "CUMPLIMIENTO";
    private const string EncabezadoMesContexto = "MES (tabla resumen)";
    private const string EncabezadoCodigoAgencia = "CODIGO AGENCIA";
    private const string EncabezadoNombreAgencia = "AGENCIA";
    private const string PrefijoEncabezadoVendedoresMes = "N° VENDEDORES ";
    private const string EncabezadoMetaAgencia = "META AGENCIA EN EL PERIODO";
    private const string EncabezadoVentasAgencia = "VENTAS AGENCIA EN EL PERIODO";
    private const string EncabezadoPuntosCobradosAgencia = "PUNTOS COBRADOS EN EL PERIODO";
    private const string EncabezadoPuntosNoDigitalizados = "PUNTOS NO DIGITALIZADOS EN EL PERIODO";
    private const string EncabezadoCumplimientoAgencia = "CUMPLIMIENTO";
    private const string TipoEjecutivo = "Ejecutivo";
    private const string FormatoDecimal = "#,##0.00";

    private readonly ExcelReporteBuilder _excelBuilder;
    private readonly IObtenerDatosSponsorParaReporteServicio _obtenerDatosSponsor;
    private readonly ILoggerPort _loggerEventGrid;

    public ExportarIncentivosPorAgenciaFlujoEjecutivoDesdeVentasServicio(
        ExcelReporteBuilder excelBuilder,
        IObtenerDatosSponsorParaReporteServicio obtenerDatosSponsor,
        ILoggerPort loggerEventGrid)
    {
        _excelBuilder = excelBuilder ?? throw new ArgumentNullException(nameof(excelBuilder));
        _obtenerDatosSponsor = obtenerDatosSponsor ?? throw new ArgumentNullException(nameof(obtenerDatosSponsor));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<byte[]> ExportarAsync(
        string datosJson,
        string filtrosJson,
        DateTime? fechaDesde,
        DateTime? fechaHasta,
        string? sponsorId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var filas = DeserializarFilas(datosJson);
            var filtros = DeserializarFiltros(filtrosJson);
            var columnasMeses = ObtenerColumnasMesesOrdenadas(filas);
            var encabezadosDetalle = EncabezadosVentasPorAgencia(columnasMeses);
            var (nombreSponsor, logoSponsor) = await ObtenerNombreYLogoSponsorSiAplicaAsync(sponsorId, cancellationToken).ConfigureAwait(false);

            ConfigurarLayout();
            EscribirHojaResumen(filas, filtros, fechaDesde, fechaHasta, nombreSponsor, logoSponsor);
            EscribirHojaDetalle(filas, filtros, columnasMeses, encabezadosDetalle, fechaDesde, fechaHasta, nombreSponsor, logoSponsor);
            return _excelBuilder.Build();
        }
        catch (ErrorOperacionException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar incentivos por agencia en Reportes", ex);
            throw new ErrorOperacionException("Error al exportar incentivos por agencia en Reportes.", ex);
        }
        finally
        {
            RestaurarLayout();
        }
    }

    private static List<FilaTablaIncentivosPorAgenciaLiteDto> DeserializarFilas(string datosJson)
    {
        if (string.IsNullOrWhiteSpace(datosJson))
        {
            return [];
        }

        var opciones = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<List<FilaTablaIncentivosPorAgenciaLiteDto>>(datosJson, opciones) ?? [];
    }

    private static IReadOnlyDictionary<string, string> DeserializarFiltros(string filtrosJson)
    {
        if (string.IsNullOrWhiteSpace(filtrosJson))
        {
            return new Dictionary<string, string>();
        }

        var opciones = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<Dictionary<string, string>>(filtrosJson, opciones)
               ?? new Dictionary<string, string>();
    }

    private async Task<(string? NombreSponsor, byte[]? LogoBytes)> ObtenerNombreYLogoSponsorSiAplicaAsync(
        string? sponsorId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sponsorId))
        {
            return (null, null);
        }

        return await _obtenerDatosSponsor.ObtenerNombreYLogoAsync(sponsorId, cancellationToken).ConfigureAwait(false);
    }

    private void EscribirHojaResumen(
        IReadOnlyList<FilaTablaIncentivosPorAgenciaLiteDto> filas,
        IReadOnlyDictionary<string, string> filtros,
        DateTime? fechaDesde,
        DateTime? fechaHasta,
        string? nombreSponsor,
        byte[]? logoSponsor)
    {
        _excelBuilder.RenombrarHojaActiva(NombreHojaResumenMensual);
        _excelBuilder.AddHeader(TituloHojaResumen, fechaDesde, fechaHasta);
        if (logoSponsor is { Length: > 0 })
        {
            _excelBuilder.AddLogo(logoSponsor);
        }

        if (!string.IsNullOrWhiteSpace(nombreSponsor))
        {
            _excelBuilder.AddSponsorNombre(nombreSponsor);
        }

        _excelBuilder.SetFiltrosProductosYZonificacion(null, null, null, ConstruirFiltrosVerticales(filtros));
        var filaInicio = _excelBuilder.PrepararCabeceraEstandarSinTabla(7);
        var hoja = _excelBuilder.ObtenerHojaActivaParaContenidoAdicional();
        var colInicio = _excelBuilder.ObtenerColumnaInicioContenidoExportacion();
        EscribirEncabezados(hoja, filaInicio, colInicio, EncabezadosResumenMensual());
        var fila = filaInicio + 1;
        foreach (var item in filas)
        {
            EscribirFilaResumen(hoja, fila, colInicio, item);
            AplicarBordesFila(hoja, fila, colInicio, 7);
            fila++;
        }

        if (filas.Count > 0)
        {
            hoja.Range(filaInicio, colInicio, fila - 1, colInicio + 6).SetAutoFilter();
        }
    }

    private void EscribirHojaDetalle(
        IReadOnlyList<FilaTablaIncentivosPorAgenciaLiteDto> filas,
        IReadOnlyDictionary<string, string> filtros,
        List<(DateTime PrimerDia, string Etiqueta)> columnasMeses,
        string[] encabezadosDetalle,
        DateTime? fechaDesde,
        DateTime? fechaHasta,
        string? nombreSponsor,
        byte[]? logoSponsor)
    {
        _excelBuilder.AgregarNuevaHoja(NombreHojaVentasPorAgencia);
        _excelBuilder.AddHeader(TituloHojaDetalle, fechaDesde, fechaHasta);
        if (logoSponsor is { Length: > 0 })
        {
            _excelBuilder.AddLogo(logoSponsor);
        }

        if (!string.IsNullOrWhiteSpace(nombreSponsor))
        {
            _excelBuilder.AddSponsorNombre(nombreSponsor);
        }

        _excelBuilder.SetFiltrosProductosYZonificacion(null, null, null, ConstruirFiltrosVerticales(filtros));
        var filaInicio = _excelBuilder.PrepararCabeceraEstandarSinTabla(encabezadosDetalle.Length);
        var hoja = _excelBuilder.ObtenerHojaActivaParaContenidoAdicional();
        var colInicio = _excelBuilder.ObtenerColumnaInicioContenidoExportacion();
        EscribirEncabezados(hoja, filaInicio, colInicio, encabezadosDetalle);
        var fila = filaInicio + 1;
        foreach (var filaMes in filas)
        {
            if (filaMes.EsFilaTotales || filaMes.Ventas == null)
            {
                continue;
            }

            foreach (var linea in filaMes.Ventas)
            {
                if (!string.Equals(linea.Tipo, TipoEjecutivo, StringComparison.OrdinalIgnoreCase) ||
                    linea.ResumenAgencia == null)
                {
                    continue;
                }

                EscribirFilaDetalleAgencia(hoja, fila, colInicio, filaMes.Mes ?? string.Empty, linea.ResumenAgencia, columnasMeses);
                AplicarBordesFila(hoja, fila, colInicio, encabezadosDetalle.Length);
                fila++;
            }
        }

        if (fila > filaInicio + 1)
        {
            hoja.Range(filaInicio, colInicio, fila - 1, colInicio + encabezadosDetalle.Length - 1).SetAutoFilter();
        }
    }

    private static IReadOnlyList<(string Etiqueta, string Valor)> ConstruirFiltrosVerticales(IReadOnlyDictionary<string, string> filtros)
    {
        if (filtros.Count == 0)
        {
            return [];
        }

        var lista = new List<(string Etiqueta, string Valor)>(filtros.Count);
        foreach (var kv in filtros.OrderBy(f => f.Key, StringComparer.OrdinalIgnoreCase))
        {
            var etiqueta = string.IsNullOrWhiteSpace(kv.Key) ? kv.Key : FormatoTexto.ConvertirAFormatoEncabezado(kv.Key);
            var valor = string.IsNullOrWhiteSpace(kv.Value) ? "Todos" : kv.Value;
            lista.Add((etiqueta, valor));
        }

        return lista;
    }

    private static void EscribirEncabezados(IXLWorksheet worksheet, int fila, int colInicio, string[] encabezados)
    {
        for (var i = 0; i < encabezados.Length; i++)
        {
            var cell = worksheet.Cell(fila, colInicio + i);
            cell.Value = encabezados[i];
            cell.Style.Font.FontName = "Calibri";
            cell.Style.Font.FontSize = 11;
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0073cf");
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Border.TopBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.RightBorder = XLBorderStyleValues.Thin;
        }
    }

    private static void AplicarBordesFila(IXLWorksheet worksheet, int fila, int colInicio, int cantidadColumnas)
    {
        for (var i = 0; i < cantidadColumnas; i++)
        {
            var celda = worksheet.Cell(fila, colInicio + i);
            celda.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            celda.Style.Border.OutsideBorderColor = XLColor.Black;
        }
    }

    private static void EscribirFilaResumen(IXLWorksheet worksheet, int fila, int colInicio, FilaTablaIncentivosPorAgenciaLiteDto dto)
    {
        worksheet.Cell(fila, colInicio).Value = dto.Mes ?? string.Empty;
        worksheet.Cell(fila, colInicio + 1).Value = dto.NumeroEjecutivos;
        EscribirDecimal(worksheet, fila, colInicio + 2, dto.MetaPeriodo);
        EscribirDecimal(worksheet, fila, colInicio + 3, dto.VentasPeriodo);
        EscribirDecimal(worksheet, fila, colInicio + 4, dto.PuntosCobradosPeriodo);
        EscribirDecimal(worksheet, fila, colInicio + 5, dto.PuntosDigitalizadosPeriodo);
        worksheet.Cell(fila, colInicio + 6).Value = dto.Cumplimiento ?? string.Empty;
    }

    private static void EscribirFilaDetalleAgencia(
        IXLWorksheet worksheet,
        int fila,
        int colInicio,
        string mesTablaResumen,
        IncentivoResumenAgenciaMesLiteDto resumen,
        List<(DateTime PrimerDia, string Etiqueta)> columnasMeses)
    {
        var col = colInicio;
        worksheet.Cell(fila, col++).Value = mesTablaResumen;
        worksheet.Cell(fila, col++).Value = resumen.CodigoAgencia ?? string.Empty;
        worksheet.Cell(fila, col++).Value = resumen.NombreAgencia ?? string.Empty;

        var mapaEjecutivosPorMes = (resumen.NumeroEjecutivosPorMes ?? []).ToDictionary(e => e.PrimerDiaMes.Date, e => e.NumeroEjecutivos);
        foreach (var (primerDia, _) in columnasMeses)
        {
            var valor = mapaEjecutivosPorMes.TryGetValue(primerDia, out var numero) ? numero : 0;
            worksheet.Cell(fila, col++).Value = valor;
        }

        EscribirDecimal(worksheet, fila, col++, resumen.MetaPeriodo);
        EscribirDecimal(worksheet, fila, col++, resumen.VentasPeriodo);
        EscribirDecimal(worksheet, fila, col++, resumen.PuntosCobradosPeriodo);
        EscribirDecimal(worksheet, fila, col++, resumen.PuntosNoDigitalizadosPeriodo);
        worksheet.Cell(fila, col).Value = resumen.Cumplimiento ?? string.Empty;
    }

    private static void EscribirDecimal(IXLWorksheet worksheet, int fila, int col, decimal valor)
    {
        var cell = worksheet.Cell(fila, col);
        cell.Value = valor;
        cell.Style.NumberFormat.Format = FormatoDecimal;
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

    private static List<(DateTime PrimerDia, string Etiqueta)> ObtenerColumnasMesesOrdenadas(
        IReadOnlyList<FilaTablaIncentivosPorAgenciaLiteDto> filas)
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
                if (!string.Equals(linea.Tipo, TipoEjecutivo, StringComparison.OrdinalIgnoreCase) || linea.ResumenAgencia == null)
                {
                    continue;
                }

                foreach (var elemento in linea.ResumenAgencia.NumeroEjecutivosPorMes ?? [])
                {
                    porDia[elemento.PrimerDiaMes.Date] = elemento.EtiquetaMes ?? elemento.PrimerDiaMes.ToString("MM/yyyy");
                }
            }
        }

        return porDia.Select(kv => (kv.Key, kv.Value)).ToList();
    }

    private void ConfigurarLayout()
    {
        _excelBuilder.ConfigurarColumnaInicioContenidoExportacion(3);
        _excelBuilder.ConfigurarColumnaLogoIzquierdoCabecera(true);
        _excelBuilder.ConfigurarLogosInsetUnaColumnaRecuadro(true);
    }

    private void RestaurarLayout()
    {
        _excelBuilder.ConfigurarLogosInsetUnaColumnaRecuadro(false);
        _excelBuilder.ConfigurarColumnaLogoIzquierdoCabecera(false);
        _excelBuilder.ConfigurarColumnaInicioContenidoExportacion(2);
    }

    private sealed class FilaTablaIncentivosPorAgenciaLiteDto
    {
        public string? Mes { get; set; }
        public int NumeroEjecutivos { get; set; }
        public decimal MetaPeriodo { get; set; }
        public decimal VentasPeriodo { get; set; }
        public decimal PuntosCobradosPeriodo { get; set; }
        public decimal PuntosDigitalizadosPeriodo { get; set; }
        public string? Cumplimiento { get; set; }
        public bool EsFilaTotales { get; set; }
        public List<VentaIncentivosMesLiteDto>? Ventas { get; set; }
    }

    private sealed class VentaIncentivosMesLiteDto
    {
        public string? Tipo { get; set; }
        public IncentivoResumenAgenciaMesLiteDto? ResumenAgencia { get; set; }
    }

    private sealed class IncentivoResumenAgenciaMesLiteDto
    {
        public string? CodigoAgencia { get; set; }
        public string? NombreAgencia { get; set; }
        public List<IncentivoResumenEjecutivosPorMesLiteDto>? NumeroEjecutivosPorMes { get; set; }
        public decimal MetaPeriodo { get; set; }
        public decimal VentasPeriodo { get; set; }
        public decimal PuntosCobradosPeriodo { get; set; }
        public decimal PuntosNoDigitalizadosPeriodo { get; set; }
        public string? Cumplimiento { get; set; }
    }

    private sealed class IncentivoResumenEjecutivosPorMesLiteDto
    {
        public DateTime PrimerDiaMes { get; set; }
        public string? EtiquetaMes { get; set; }
        public int NumeroEjecutivos { get; set; }
    }
}
