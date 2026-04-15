using System.Runtime.ExceptionServices;
using System.Text.Json;
using ClosedXML.Excel;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Exportacion.Excel;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Genera un Excel ejecutivo (cabecera, logo, filtros) con dos hojas: datos de <c>incentivos-por-puntos/consultar</c> y de <c>consultar-total</c>.
/// </summary>
public sealed partial class ExportarIncentivosPorPuntosConsultaYTotalDesdeVentasServicio
{
    private const string NombreHojaConsultar = "Consultar por agencia";
    private const string NombreHojaTotal = "Resumen por mes";
    private const string TituloHojaConsultar = "Incentivos por puntos — por agencia";
    private const string TituloHojaTotal = "Incentivos por puntos — resumen por mes";
    private const string TituloBloqueEjecutivos = "Ventas realizadas por ejecutivo";
    private const string PrefijoEncabezadoVendedoresMes = "N° vendedores ";
    private const string FormatoDecimal = "#,##0.00";
    private const string MensajeErrorExportar = "Error al exportar incentivos por puntos en Reportes.";

    private static readonly JsonSerializerOptions OpcionesJsonDeserializacion = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ExcelReporteBuilder _excelBuilder;
    private readonly IObtenerDatosSponsorParaReporteServicio _obtenerDatosSponsor;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el servicio de exportación.
    /// </summary>
    /// <param name="excelBuilder">Constructor de Excel compartido.</param>
    /// <param name="obtenerDatosSponsor">Resolución de nombre y logo del sponsor.</param>
    /// <param name="loggerEventGrid">Logger.</param>
    public ExportarIncentivosPorPuntosConsultaYTotalDesdeVentasServicio(
        ExcelReporteBuilder excelBuilder,
        IObtenerDatosSponsorParaReporteServicio obtenerDatosSponsor,
        ILoggerPort loggerEventGrid)
    {
        _excelBuilder = excelBuilder ?? throw new ArgumentNullException(nameof(excelBuilder));
        _obtenerDatosSponsor = obtenerDatosSponsor ?? throw new ArgumentNullException(nameof(obtenerDatosSponsor));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Construye el libro Excel con dos hojas a partir de los JSON devueltos por Ventas vía gRPC.
    /// </summary>
    /// <param name="datosConsultarJson">JSON de la respuesta <c>consultar</c> (sin paginación).</param>
    /// <param name="datosTotalJson">JSON de la respuesta <c>consultar-total</c>.</param>
    /// <param name="filtrosJson">Diccionario serializado de filtros aplicados.</param>
    /// <param name="fechaDesde">Inicio de período para cabecera.</param>
    /// <param name="fechaHasta">Fin de período para cabecera.</param>
    /// <param name="sponsorId">Identificador del sponsor para logo y nombre.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Contenido del archivo <c>.xlsx</c>.</returns>
    public async Task<byte[]> ExportarAsync(
        string datosConsultarJson,
        string datosTotalJson,
        string filtrosJson,
        DateTime? fechaDesde,
        DateTime? fechaHasta,
        string? sponsorId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            ConfigurarLayout();
            var filasConsultar = DeserializarFilasConsultar(datosConsultarJson);
            var filasTotal = DeserializarFilasTotal(datosTotalJson);
            var filtros = DeserializarFiltros(filtrosJson);
            var clavesMes = ObtenerClavesMesOrdenadas(filasConsultar);
            var (nombreSponsor, logoSponsor) = await ObtenerNombreYLogoSponsorSiAplicaAsync(sponsorId, cancellationToken)
                .ConfigureAwait(false);
            var encabezado = new ContextoEncabezadoHojaExportacion(fechaDesde, fechaHasta, nombreSponsor, logoSponsor);

            EscribirHojaConsultar(filasConsultar, filtros, clavesMes, encabezado);
            EscribirHojaTotal(filasTotal, filtros, encabezado);
            return _excelBuilder.Build();
        }
        catch (Exception ex)
        {
            if (ex is ErrorOperacionException errorOperacion)
            {
                ExceptionDispatchInfo.Capture(errorOperacion).Throw();
            }

            _loggerEventGrid.Error(MensajeErrorExportar, ex);
            throw new ErrorOperacionException(MensajeErrorExportar, ex);
        }
        finally
        {
            RestaurarLayout();
        }
    }

    private void EscribirHojaConsultar(
        IReadOnlyList<FilaPorAgenciaPuntosJson> filas,
        IReadOnlyDictionary<string, string> filtros,
        IReadOnlyList<string> clavesMes,
        ContextoEncabezadoHojaExportacion encabezado)
    {
        _excelBuilder.RenombrarHojaActiva(NombreHojaConsultar);
        _excelBuilder.AddHeader(TituloHojaConsultar, encabezado.FechaDesde, encabezado.FechaHasta);
        if (encabezado.LogoSponsor is { Length: > 0 })
        {
            _excelBuilder.AddLogo(encabezado.LogoSponsor);
        }

        if (!string.IsNullOrWhiteSpace(encabezado.NombreSponsor))
        {
            _excelBuilder.AddSponsorNombre(encabezado.NombreSponsor);
        }

        _excelBuilder.SetFiltrosProductosYZonificacion(null, null, null, ConstruirFiltrosVerticales(filtros));

        var encabezadosAgencia = ConstruirEncabezadosTablaAgencia(clavesMes);
        var numColumnasAgencia = encabezadosAgencia.Length;
        var filaInicioAgencia = _excelBuilder.PrepararCabeceraEstandarSinTabla(numColumnasAgencia);
        var hoja = _excelBuilder.ObtenerHojaActivaParaContenidoAdicional();
        var colInicio = _excelBuilder.ObtenerColumnaInicioContenidoExportacion();
        EscribirEncabezados(hoja, filaInicioAgencia, colInicio, encabezadosAgencia);
        var fila = filaInicioAgencia + 1;
        foreach (var item in filas)
        {
            EscribirFilaAgencia(hoja, fila, colInicio, item, clavesMes);
            AplicarBordesFila(hoja, fila, colInicio, numColumnasAgencia);
            fila++;
        }

        if (filas.Count > 0)
        {
            hoja.Range(filaInicioAgencia, colInicio, fila - 1, colInicio + numColumnasAgencia - 1).SetAutoFilter();
        }

        var filaBloqueEjecutivos = fila + 2;
        hoja.Cell(filaBloqueEjecutivos, colInicio).Value = TituloBloqueEjecutivos;
        hoja.Cell(filaBloqueEjecutivos, colInicio).Style.Font.Bold = true;
        hoja.Cell(filaBloqueEjecutivos, colInicio).Style.Font.FontSize = 12;

        const int columnasEjecutivos = 11;
        var filaEncEjecutivos = filaBloqueEjecutivos + 1;
        var encabezadosEjecutivos = EncabezadosTablaEjecutivos();
        EscribirEncabezados(hoja, filaEncEjecutivos, colInicio, encabezadosEjecutivos);
        var filaDatosEj = filaEncEjecutivos + 1;
        foreach (var agencia in filas)
        {
            var textoAgencia = agencia.TextoAgencia ?? string.Empty;
            foreach (var ej in agencia.VentasRealizadasPorEjecutivo ?? [])
            {
                EscribirFilaEjecutivo(hoja, filaDatosEj, colInicio, textoAgencia, ej);
                AplicarBordesFila(hoja, filaDatosEj, colInicio, columnasEjecutivos);
                filaDatosEj++;
            }
        }

        if (filas.Sum(f => f.VentasRealizadasPorEjecutivo?.Count ?? 0) > 0)
        {
            hoja.Range(filaEncEjecutivos, colInicio, filaDatosEj - 1, colInicio + columnasEjecutivos - 1).SetAutoFilter();
        }
    }

    private void EscribirHojaTotal(
        IReadOnlyList<FilaTotalPorMesPuntosJson> filas,
        IReadOnlyDictionary<string, string> filtros,
        ContextoEncabezadoHojaExportacion encabezado)
    {
        _excelBuilder.AgregarNuevaHoja(NombreHojaTotal);
        _excelBuilder.AddHeader(TituloHojaTotal, encabezado.FechaDesde, encabezado.FechaHasta);
        if (encabezado.LogoSponsor is { Length: > 0 })
        {
            _excelBuilder.AddLogo(encabezado.LogoSponsor);
        }

        if (!string.IsNullOrWhiteSpace(encabezado.NombreSponsor))
        {
            _excelBuilder.AddSponsorNombre(encabezado.NombreSponsor);
        }

        _excelBuilder.SetFiltrosProductosYZonificacion(null, null, null, ConstruirFiltrosVerticales(filtros));

        var encabezados = EncabezadosTablaTotal();
        var numColumnas = encabezados.Length;
        var filaInicio = _excelBuilder.PrepararCabeceraEstandarSinTabla(numColumnas);
        var hoja = _excelBuilder.ObtenerHojaActivaParaContenidoAdicional();
        var colInicio = _excelBuilder.ObtenerColumnaInicioContenidoExportacion();
        EscribirEncabezados(hoja, filaInicio, colInicio, encabezados);
        var fila = filaInicio + 1;
        foreach (var item in filas)
        {
            EscribirFilaTotal(hoja, fila, colInicio, item);
            AplicarBordesFila(hoja, fila, colInicio, numColumnas);
            if (item.EsFilaTotales)
            {
                for (var c = 0; c < numColumnas; c++)
                {
                    hoja.Cell(fila, colInicio + c).Style.Font.Bold = true;
                }
            }

            fila++;
        }

        if (filas.Count > 0)
        {
            hoja.Range(filaInicio, colInicio, fila - 1, colInicio + numColumnas - 1).SetAutoFilter();
        }
    }

    private static string[] ConstruirEncabezadosTablaAgencia(IReadOnlyList<string> clavesMes)
    {
        var lista = new List<string>
        {
            "Código agencia",
            "Agencia",
            "Meta período",
            "Meta en puntos",
            "Ventas período",
            "Puntos cobrados",
            "Puntos no digitalizados",
            "Cumplimiento"
        };

        foreach (var mes in clavesMes)
        {
            lista.Add(PrefijoEncabezadoVendedoresMes + mes);
        }

        return lista.ToArray();
    }

    private static string[] EncabezadosTablaEjecutivos() =>
    [
        "Agencia (fila)",
        "Id vendedor",
        "Identificación",
        "Nombre vendedor",
        "Perfil",
        "Agencia (ejecutivo)",
        "Puntos vendidos",
        "Puntos no cobrados",
        "Puntos cobrados",
        "Puntos cobrados meses anteriores",
        "Puntos no digitalizados"
    ];

    private static string[] EncabezadosTablaTotal() =>
    [
        "Mes",
        "N° ejecutivos",
        "Meta período",
        "Meta en puntos",
        "Ventas período",
        "Puntos cobrados",
        "Puntos digitalizados",
        "Cumplimiento",
        "Fila totales"
    ];

    private static void EscribirFilaAgencia(
        IXLWorksheet hoja,
        int fila,
        int colInicio,
        FilaPorAgenciaPuntosJson dto,
        IReadOnlyList<string> clavesMes)
    {
        hoja.Cell(fila, colInicio).Value = dto.CodigoAgencia ?? string.Empty;
        hoja.Cell(fila, colInicio + 1).Value = dto.TextoAgencia ?? string.Empty;
        EscribirDecimal(hoja, fila, colInicio + 2, dto.MetaAgenciaEnElPeriodo);
        hoja.Cell(fila, colInicio + 3).Value = dto.MetaDelPeriodoEsEnPuntos ? "Sí" : "No";
        EscribirDecimal(hoja, fila, colInicio + 4, dto.NumeroVentasAgenciasDelPeriodo);
        EscribirDecimal(hoja, fila, colInicio + 5, dto.PuntosCobradosEnElPeriodo);
        EscribirDecimal(hoja, fila, colInicio + 6, dto.PuntosNoDigitalizadosEnElPeriodo);
        hoja.Cell(fila, colInicio + 7).Value = dto.Cumplimiento ?? string.Empty;
        var col = colInicio + 8;
        foreach (var mes in clavesMes)
        {
            var n = 0;
            if (dto.NumeroVendedoresPorMes != null
                && dto.NumeroVendedoresPorMes.TryGetValue(mes, out var valor))
            {
                n = valor;
            }

            hoja.Cell(fila, col).Value = n;
            col++;
        }
    }

    private static void EscribirFilaEjecutivo(
        IXLWorksheet hoja,
        int fila,
        int colInicio,
        string textoAgenciaFila,
        VentaEjecutivoPuntosJson ej)
    {
        hoja.Cell(fila, colInicio).Value = textoAgenciaFila;
        hoja.Cell(fila, colInicio + 1).Value = ej.IdVendedor ?? string.Empty;
        hoja.Cell(fila, colInicio + 2).Value = ej.IdentificacionVendedor ?? string.Empty;
        hoja.Cell(fila, colInicio + 3).Value = ej.NombreVendedor ?? string.Empty;
        hoja.Cell(fila, colInicio + 4).Value = ej.Perfil ?? string.Empty;
        hoja.Cell(fila, colInicio + 5).Value = ej.NombreAgencia ?? string.Empty;
        EscribirDecimal(hoja, fila, colInicio + 6, ej.PuntosVendidos);
        EscribirDecimal(hoja, fila, colInicio + 7, ej.PuntosNoCobrados);
        EscribirDecimal(hoja, fila, colInicio + 8, ej.PuntosCobrados);
        EscribirDecimal(hoja, fila, colInicio + 9, ej.PuntosCobradosMesesAnteriores);
        EscribirDecimal(hoja, fila, colInicio + 10, ej.PuntosNoDigitalizados);
    }

    private static void EscribirFilaTotal(IXLWorksheet hoja, int fila, int colInicio, FilaTotalPorMesPuntosJson dto)
    {
        hoja.Cell(fila, colInicio).Value = dto.Mes ?? string.Empty;
        hoja.Cell(fila, colInicio + 1).Value = dto.NumeroEjecutivos;
        EscribirDecimal(hoja, fila, colInicio + 2, dto.MetaPeriodoPuntos);
        hoja.Cell(fila, colInicio + 3).Value = dto.MetaPeriodoEsEnPuntos ? "Sí" : "No";
        EscribirDecimal(hoja, fila, colInicio + 4, dto.NumeroVentasPeriodo);
        EscribirDecimal(hoja, fila, colInicio + 5, dto.PuntosCobradosPeriodo);
        EscribirDecimal(hoja, fila, colInicio + 6, dto.PuntosDigitalizadosPeriodo);
        hoja.Cell(fila, colInicio + 7).Value = dto.Cumplimiento ?? string.Empty;
        hoja.Cell(fila, colInicio + 8).Value = dto.EsFilaTotales ? "Sí" : "No";
    }

    private static List<string> ObtenerClavesMesOrdenadas(IReadOnlyList<FilaPorAgenciaPuntosJson> filas)
    {
        var conjunto = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var fila in filas)
        {
            if (fila.NumeroVendedoresPorMes == null)
            {
                continue;
            }

            foreach (var kv in fila.NumeroVendedoresPorMes)
            {
                conjunto.Add(kv.Key);
            }
        }

        return conjunto.OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static List<FilaPorAgenciaPuntosJson> DeserializarFilasConsultar(string datosJson)
    {
        if (string.IsNullOrWhiteSpace(datosJson))
        {
            return [];
        }

        using var documento = JsonDocument.Parse(datosJson);
        var raiz = documento.RootElement;
        if (raiz.ValueKind == JsonValueKind.Array)
        {
            return JsonSerializer.Deserialize<List<FilaPorAgenciaPuntosJson>>(datosJson, OpcionesJsonDeserializacion) ?? [];
        }

        if (raiz.ValueKind == JsonValueKind.Object)
        {
            foreach (var nombre in new[] { "filas", "Filas" })
            {
                if (raiz.TryGetProperty(nombre, out var elementoFilas)
                    && elementoFilas.ValueKind == JsonValueKind.Array)
                {
                    return JsonSerializer.Deserialize<List<FilaPorAgenciaPuntosJson>>(
                        elementoFilas.GetRawText(),
                        OpcionesJsonDeserializacion) ?? [];
                }
            }
        }

        return [];
    }

    private static List<FilaTotalPorMesPuntosJson> DeserializarFilasTotal(string datosJson)
    {
        if (string.IsNullOrWhiteSpace(datosJson))
        {
            return [];
        }

        using var documento = JsonDocument.Parse(datosJson);
        var raiz = documento.RootElement;
        if (raiz.ValueKind == JsonValueKind.Array)
        {
            return JsonSerializer.Deserialize<List<FilaTotalPorMesPuntosJson>>(datosJson, OpcionesJsonDeserializacion) ?? [];
        }

        if (raiz.ValueKind == JsonValueKind.Object)
        {
            foreach (var nombre in new[] { "filas", "Filas" })
            {
                if (raiz.TryGetProperty(nombre, out var elementoFilas)
                    && elementoFilas.ValueKind == JsonValueKind.Array)
                {
                    return JsonSerializer.Deserialize<List<FilaTotalPorMesPuntosJson>>(
                        elementoFilas.GetRawText(),
                        OpcionesJsonDeserializacion) ?? [];
                }
            }

            var comoRaiz = JsonSerializer.Deserialize<RaizTotalPuntosJson>(datosJson, OpcionesJsonDeserializacion);
            if (comoRaiz?.Filas != null)
            {
                return comoRaiz.Filas;
            }
        }

        return [];
    }

    private static Dictionary<string, string> DeserializarFiltros(string filtrosJson)
    {
        if (string.IsNullOrWhiteSpace(filtrosJson))
        {
            return [];
        }

        return JsonSerializer.Deserialize<Dictionary<string, string>>(filtrosJson, OpcionesJsonDeserializacion)
               ?? [];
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

    private static List<(string Etiqueta, string Valor)> ConstruirFiltrosVerticales(IReadOnlyDictionary<string, string> filtros)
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

    private static void EscribirDecimal(IXLWorksheet worksheet, int fila, int col, decimal valor)
    {
        var cell = worksheet.Cell(fila, col);
        cell.Value = valor;
        cell.Style.NumberFormat.Format = FormatoDecimal;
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

    private sealed record ContextoEncabezadoHojaExportacion(
        DateTime? FechaDesde,
        DateTime? FechaHasta,
        string? NombreSponsor,
        byte[]? LogoSponsor);
}
