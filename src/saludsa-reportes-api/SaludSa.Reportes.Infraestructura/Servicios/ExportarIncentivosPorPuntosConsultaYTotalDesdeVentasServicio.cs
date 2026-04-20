using System.Runtime.ExceptionServices;
using System.Text.Json;
using ClosedXML.Excel;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Exportacion.Excel;
using Reportes.Infraestructura.Helpers;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Genera un Excel ejecutivo en una sola hoja alineado a la vista web: «Tabla de Incentivos» (consultar-total) y «Ventas realizadas» (consultar),
/// reutilizando <see cref="ExcelReporteBuilder"/> (cabecera corporativa, merges y filtros) sin modificar su código interno.
/// </summary>
public sealed partial class ExportarIncentivosPorPuntosConsultaYTotalDesdeVentasServicio
    : IExportadorExcelIncentivosConsultaYTotal
{
    private const string NombreHojaIncentivosPorPuntos = "Incentivos por puntos";
    private const string TituloDocumentoExcel = "Incentivos por puntos";
    private const string TituloSeccionTablaIncentivos = "Tabla de Incentivos";
    private const string TituloSeccionVentasRealizadas = "Ventas realizadas";
    private const string FormatoDecimal = "#,##0.00";
    private const string MensajeErrorExportar = "Error al exportar incentivos por puntos en Reportes.";
    private const double AnchoMinimoColumnaTrasAjuste = 12.0;

    private static readonly JsonSerializerOptions OpcionesJsonDeserializacion = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ExcelReporteBuilder _excelBuilder;
    private readonly IObtenerDatosSponsorParaReporteServicio _obtenerDatosSponsor;
    private readonly IUsuariosGrpcClient _usuariosGrpc;
    private readonly IResolverNombresFiltrosServicio _resolverNombresFiltros;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el servicio de exportación.
    /// </summary>
    /// <param name="excelBuilder">Constructor de Excel compartido.</param>
    /// <param name="obtenerDatosSponsor">Resolución de nombre y logo del sponsor.</param>
    /// <param name="usuariosGrpc">Cliente gRPC Usuarios para resolver zonificación de lugares en cabecera.</param>
    /// <param name="resolverNombresFiltros">Resolución de IdAffinity de región/zona/agencia a nombres en cabecera.</param>
    /// <param name="loggerEventGrid">Logger.</param>
    public ExportarIncentivosPorPuntosConsultaYTotalDesdeVentasServicio(
        ExcelReporteBuilder excelBuilder,
        IObtenerDatosSponsorParaReporteServicio obtenerDatosSponsor,
        IUsuariosGrpcClient usuariosGrpc,
        IResolverNombresFiltrosServicio resolverNombresFiltros,
        ILoggerPort loggerEventGrid)
    {
        _excelBuilder = excelBuilder ?? throw new ArgumentNullException(nameof(excelBuilder));
        _obtenerDatosSponsor = obtenerDatosSponsor ?? throw new ArgumentNullException(nameof(obtenerDatosSponsor));
        _usuariosGrpc = usuariosGrpc ?? throw new ArgumentNullException(nameof(usuariosGrpc));
        _resolverNombresFiltros = resolverNombresFiltros ?? throw new ArgumentNullException(nameof(resolverNombresFiltros));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Construye el libro Excel con una hoja a partir de los JSON devueltos por Ventas vía gRPC.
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
            AplicarLayoutExportacionIncentivosPorPuntos();
            var filasConsultar = DeserializarFilasConsultar(datosConsultarJson);
            var filasTotal = DeserializarFilasTotal(datosTotalJson);
            var filtrosVentas = DeserializarFiltros(filtrosJson);
            var filtrosCabecera = await IncentivosExportacionCabeceraFiltrosVentasTransformador
                .PrepararFiltrosCabeceraAsync(
                    filtrosVentas,
                    _usuariosGrpc,
                    _resolverNombresFiltros,
                    _loggerEventGrid,
                    cancellationToken)
                .ConfigureAwait(false);
            var clavesMes = ObtenerClavesMesOrdenadas(filasConsultar);
            var (nombreSponsor, logoSponsor) = await ObtenerNombreYLogoSponsorSiAplicaAsync(sponsorId, cancellationToken)
                .ConfigureAwait(false);
            var encabezado = new ContextoEncabezadoHojaExportacion(fechaDesde, fechaHasta, nombreSponsor, logoSponsor);

            EscribirHojaUnicaDosSecciones(filasTotal, filasConsultar, filtrosCabecera, clavesMes, encabezado);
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
            RestaurarLayoutExportacionIncentivosPorPuntos();
        }
    }

    private void EscribirHojaUnicaDosSecciones(
        IReadOnlyList<FilaTotalPorMesPuntosJson> filasTotal,
        IReadOnlyList<FilaPorAgenciaPuntosJson> filasConsultar,
        IReadOnlyDictionary<string, string> filtros,
        IReadOnlyList<string> clavesMes,
        ContextoEncabezadoHojaExportacion encabezado)
    {
        _excelBuilder.RenombrarHojaActiva(NombreHojaIncentivosPorPuntos);
        _excelBuilder.AddHeader(TituloDocumentoExcel, encabezado.FechaDesde, encabezado.FechaHasta);
        if (encabezado.LogoSponsor is { Length: > 0 })
        {
            _excelBuilder.AddLogo(encabezado.LogoSponsor);
        }

        if (!string.IsNullOrWhiteSpace(encabezado.NombreSponsor))
        {
            _excelBuilder.AddSponsorNombre(encabezado.NombreSponsor);
        }

        _excelBuilder.SetFiltrosProductosYZonificacion(null, null, null, ConstruirFiltrosVerticales(filtros));

        var encabezadosIncentivos = EncabezadosTablaIncentivosResumen();
        var encabezadosVentas = ConstruirEncabezadosTablaVentasRealizadas(clavesMes);
        var anchoCabecera = Math.Max(encabezadosIncentivos.Length, encabezadosVentas.Length);

        var filaInicioContenido = _excelBuilder.PrepararCabeceraEstandarSinTabla(anchoCabecera);
        var hoja = _excelBuilder.ObtenerHojaActivaParaContenidoAdicional();
        var colInicio = _excelBuilder.ObtenerColumnaInicioContenidoExportacion();

        var fila = filaInicioContenido;
        EscribirTituloSeccion(hoja, fila, colInicio, TituloSeccionTablaIncentivos);
        fila++;

        EscribirEncabezados(hoja, fila, colInicio, encabezadosIncentivos);
        var filaEncIncentivos = fila;
        fila++;
        foreach (var item in filasTotal)
        {
            EscribirFilaIncentivosResumen(hoja, fila, colInicio, item);
            AplicarBordesFila(hoja, fila, colInicio, encabezadosIncentivos.Length);
            if (item.EsFilaTotales)
            {
                for (var c = 0; c < encabezadosIncentivos.Length; c++)
                {
                    hoja.Cell(fila, colInicio + c).Style.Font.Bold = true;
                }
            }

            fila++;
        }

        if (filasTotal.Count > 0)
        {
            hoja.Range(filaEncIncentivos, colInicio, fila - 1, colInicio + encabezadosIncentivos.Length - 1).SetAutoFilter();
        }

        fila += 2;

        EscribirTituloSeccion(hoja, fila, colInicio, TituloSeccionVentasRealizadas);
        fila++;

        EscribirEncabezados(hoja, fila, colInicio, encabezadosVentas);
        var filaEncVentas = fila;
        fila++;
        foreach (var item in filasConsultar)
        {
            EscribirFilaVentasRealizadas(hoja, fila, colInicio, item, clavesMes);
            AplicarBordesFila(hoja, fila, colInicio, encabezadosVentas.Length);
            fila++;
        }

        if (filasConsultar.Count > 0)
        {
            hoja.Range(filaEncVentas, colInicio, fila - 1, colInicio + encabezadosVentas.Length - 1).SetAutoFilter();
        }

        AjustarAnchosColumnasHoja(hoja, filaInicioContenido, colInicio, encabezadosIncentivos.Length, encabezadosVentas.Length);
    }

    /// <summary>
    /// Encabezados alineados a la grilla «Tabla de Incentivos» de la UI (totales por mes).
    /// </summary>
    private static string[] EncabezadosTablaIncentivosResumen() =>
    [
        "MES",
        "N° EJECUTIVOS",
        "META PERÍODO",
        "VENTAS PERÍODO",
        "PUNTOS COBRADOS EN EL PERÍODO"
    ];

    private static string[] ConstruirEncabezadosTablaVentasRealizadas(IReadOnlyList<string> clavesMes)
    {
        var lista = new List<string> { "Código Agencia", "AGENCIA" };
        foreach (var mes in clavesMes)
        {
            lista.Add(FormatearMesComoEncabezado(mes));
        }

        return lista.ToArray();
    }

    private static string FormatearMesComoEncabezado(string claveMes)
    {
        if (string.IsNullOrWhiteSpace(claveMes))
        {
            return string.Empty;
        }

        var t = claveMes.Trim();
        return t.ToUpperInvariant();
    }

    private static void EscribirFilaIncentivosResumen(IXLWorksheet hoja, int fila, int colInicio, FilaTotalPorMesPuntosJson dto)
    {
        hoja.Cell(fila, colInicio).Value = dto.Mes ?? string.Empty;
        hoja.Cell(fila, colInicio + 1).Value = dto.NumeroEjecutivos;
        EscribirDecimal(hoja, fila, colInicio + 2, dto.MetaPeriodoPuntos);
        EscribirDecimal(hoja, fila, colInicio + 3, dto.NumeroVentasPeriodo);
        EscribirDecimal(hoja, fila, colInicio + 4, dto.PuntosCobradosPeriodo);
    }

    private static void EscribirFilaVentasRealizadas(
        IXLWorksheet hoja,
        int fila,
        int colInicio,
        FilaPorAgenciaPuntosJson dto,
        IReadOnlyList<string> clavesMes)
    {
        hoja.Cell(fila, colInicio).Value = dto.CodigoAgencia ?? string.Empty;
        hoja.Cell(fila, colInicio + 1).Value = dto.TextoAgencia ?? string.Empty;
        var col = colInicio + 2;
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

    private static void EscribirTituloSeccion(IXLWorksheet hoja, int fila, int colInicio, string texto)
    {
        var celda = hoja.Cell(fila, colInicio);
        celda.Value = texto;
        celda.Style.Font.FontName = "Roboto";
        celda.Style.Font.FontSize = 14;
        celda.Style.Font.Bold = true;
        celda.Style.Font.FontColor = XLColor.FromHtml("#00338D");
    }

    private static void AjustarAnchosColumnasHoja(
        IXLWorksheet hoja,
        int filaInicioContenido,
        int colInicio,
        int columnasIncentivos,
        int columnasVentas)
    {
        var ultimaFila = hoja.LastRowUsed()?.RowNumber();
        if (ultimaFila is null || ultimaFila < filaInicioContenido)
        {
            return;
        }

        var maxColumnas = Math.Max(columnasIncentivos, columnasVentas);
        for (var offset = 0; offset < maxColumnas; offset++)
        {
            var col = colInicio + offset;
            var columna = hoja.Column(col);
            columna.AdjustToContents(filaInicioContenido, ultimaFila.Value);
            if (columna.Width < AnchoMinimoColumnaTrasAjuste)
            {
                columna.Width = AnchoMinimoColumnaTrasAjuste;
            }
        }
    }

    private static List<string> ObtenerClavesMesOrdenadas(IReadOnlyList<FilaPorAgenciaPuntosJson> filas)
    {
        var conjunto = filas
            .Select(fila => fila.NumeroVendedoresPorMes)
            .Where(dict => dict is not null)
            .SelectMany(dict => dict!.Keys)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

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

    /// <summary>
    /// Misma convención que otros exports de incentivos: contenido desde columna B, logo Nexsa alineado e inset de cabecera.
    /// Restaurar en <c>finally</c> porque el builder es scoped compartido.
    /// </summary>
    private void AplicarLayoutExportacionIncentivosPorPuntos()
    {
        _excelBuilder.ConfigurarColumnaInicioContenidoExportacion(2);
        _excelBuilder.ConfigurarColumnaLogoIzquierdoCabecera(true);
        _excelBuilder.ConfigurarLogosInsetUnaColumnaRecuadro(true);
    }

    private void RestaurarLayoutExportacionIncentivosPorPuntos()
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
