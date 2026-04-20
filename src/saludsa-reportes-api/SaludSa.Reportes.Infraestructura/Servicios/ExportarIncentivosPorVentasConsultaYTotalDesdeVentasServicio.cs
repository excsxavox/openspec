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
/// Genera un Excel ejecutivo (cabecera desde columna B, logo, filtros sin <c>Id tenant</c>, <c>Id lugar</c> como zonificación)
/// con dos hojas: datos de <c>incentivos-por-ventas/consultar</c> y de <c>consultar-total</c>.
/// </summary>
public sealed partial class ExportarIncentivosPorVentasConsultaYTotalDesdeVentasServicio
    : IExportadorExcelIncentivosConsultaYTotal
{
    private const string NombreHojaConsultar = "Por periodo";
    private const string NombreHojaTotal = "Total periodo";
    private const string TituloHojaConsultar = "Incentivos por ventas — tabla por periodo";
    private const string TituloHojaTotal = "Incentivos por ventas — total del periodo";
    private const string FormatoDecimal = "#,##0.00";
    private const string MensajeErrorExportar = "Error al exportar incentivos por ventas en Reportes.";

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
    public ExportarIncentivosPorVentasConsultaYTotalDesdeVentasServicio(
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
    /// Construye el libro Excel con dos hojas a partir de los JSON devueltos por Ventas vía gRPC.
    /// </summary>
    /// <param name="datosConsultarJson">JSON de la respuesta <c>consultar</c> (sin paginación).</param>
    /// <param name="datosTotalJson">JSON de la respuesta <c>consultar-total</c> (objeto único).</param>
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
            var (ciudad, departamento, filasConsultar) = DeserializarConsultar(datosConsultarJson);
            var total = DeserializarTotal(datosTotalJson);
            var filtrosVentas = DeserializarFiltros(filtrosJson);
            var filtrosCabecera = await IncentivosExportacionCabeceraFiltrosVentasTransformador
                .PrepararFiltrosCabeceraAsync(
                    filtrosVentas,
                    _usuariosGrpc,
                    _resolverNombresFiltros,
                    _loggerEventGrid,
                    cancellationToken)
                .ConfigureAwait(false);
            var filtrosConGeografia = CombinarFiltrosConCabeceraGeografia(filtrosCabecera, ciudad, departamento);
            var (nombreSponsor, logoSponsor) = await ObtenerNombreYLogoSponsorSiAplicaAsync(sponsorId, cancellationToken)
                .ConfigureAwait(false);
            var encabezado = new ContextoEncabezadoHojaExportacion(fechaDesde, fechaHasta, nombreSponsor, logoSponsor);

            EscribirHojaConsultar(filasConsultar, filtrosConGeografia, encabezado);
            EscribirHojaTotal(total, filtrosConGeografia, encabezado);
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
        IReadOnlyList<FilaConsultarIncentivosVentasJson> filas,
        IReadOnlyDictionary<string, string> filtros,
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

        var encabezados = EncabezadosTablaConsultar();
        var numColumnas = encabezados.Length;
        var filaInicio = _excelBuilder.PrepararCabeceraEstandarSinTabla(numColumnas);
        var hoja = _excelBuilder.ObtenerHojaActivaParaContenidoAdicional();
        var colInicio = _excelBuilder.ObtenerColumnaInicioContenidoExportacion();
        EscribirEncabezados(hoja, filaInicio, colInicio, encabezados);
        var fila = filaInicio + 1;
        foreach (var item in filas)
        {
            EscribirFilaConsultar(hoja, fila, colInicio, item);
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

    private void EscribirHojaTotal(
        TotalIncentivosVentasJson? total,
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
        var filaDatos = filaInicio + 1;
        EscribirFilaTotal(hoja, filaDatos, colInicio, total);
        AplicarBordesFila(hoja, filaDatos, colInicio, numColumnas);
        hoja.Range(filaInicio, colInicio, filaDatos, colInicio + numColumnas - 1).SetAutoFilter();
    }

    private static string[] EncabezadosTablaConsultar() =>
    [
        "Periodo",
        "N° vendedores",
        "Meta departamento en el periodo",
        "Ventas departamento en el periodo",
        "Cumplimiento",
        "Es fila totales"
    ];

    private static string[] EncabezadosTablaTotal() =>
    [
        "Mes",
        "N° ejecutivos",
        "Meta período",
        "Ventas período",
        "Cumplimiento"
    ];

    private static void EscribirFilaConsultar(IXLWorksheet hoja, int fila, int colInicio, FilaConsultarIncentivosVentasJson dto)
    {
        hoja.Cell(fila, colInicio).Value = dto.Periodo ?? string.Empty;
        hoja.Cell(fila, colInicio + 1).Value = dto.NumeroVendedores;
        EscribirDecimal(hoja, fila, colInicio + 2, dto.MetaDepartamentoEnElPeriodo);
        EscribirDecimal(hoja, fila, colInicio + 3, dto.VentasDepartamentoEnElPeriodo);
        hoja.Cell(fila, colInicio + 4).Value = dto.Cumplimiento ?? string.Empty;
        hoja.Cell(fila, colInicio + 5).Value = dto.EsFilaTotales ? "Sí" : "No";
    }

    private static void EscribirFilaTotal(IXLWorksheet hoja, int fila, int colInicio, TotalIncentivosVentasJson? dto)
    {
        if (dto == null)
        {
            hoja.Cell(fila, colInicio).Value = string.Empty;
            hoja.Cell(fila, colInicio + 1).Value = 0;
            EscribirDecimal(hoja, fila, colInicio + 2, 0);
            EscribirDecimal(hoja, fila, colInicio + 3, 0);
            hoja.Cell(fila, colInicio + 4).Value = string.Empty;
            return;
        }

        hoja.Cell(fila, colInicio).Value = dto.Mes ?? string.Empty;
        hoja.Cell(fila, colInicio + 1).Value = dto.NumeroEjecutivos;
        EscribirDecimal(hoja, fila, colInicio + 2, dto.MetaPeriodo);
        EscribirDecimal(hoja, fila, colInicio + 3, dto.VentasPeriodo);
        hoja.Cell(fila, colInicio + 4).Value = dto.Cumplimiento ?? string.Empty;
    }

    private static (string Ciudad, string Departamento, List<FilaConsultarIncentivosVentasJson> Filas) DeserializarConsultar(
        string datosJson)
    {
        if (string.IsNullOrWhiteSpace(datosJson))
        {
            return (string.Empty, string.Empty, []);
        }

        var raiz = JsonSerializer.Deserialize<RaizConsultarIncentivosVentasJson>(datosJson, OpcionesJsonDeserializacion);
        if (raiz == null)
        {
            return (string.Empty, string.Empty, []);
        }

        var filas = raiz.Filas ?? [];
        return (raiz.Ciudad ?? string.Empty, raiz.Departamento ?? string.Empty, filas);
    }

    private static TotalIncentivosVentasJson? DeserializarTotal(string datosJson)
    {
        if (string.IsNullOrWhiteSpace(datosJson))
        {
            return null;
        }

        return JsonSerializer.Deserialize<TotalIncentivosVentasJson>(datosJson, OpcionesJsonDeserializacion);
    }

    private static Dictionary<string, string> CombinarFiltrosConCabeceraGeografia(
        IReadOnlyDictionary<string, string> filtros,
        string ciudad,
        string departamento)
    {
        var resultado = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in filtros)
        {
            resultado[kv.Key] = kv.Value;
        }

        if (!string.IsNullOrWhiteSpace(ciudad))
        {
            resultado["Ciudad"] = ciudad;
        }

        if (!string.IsNullOrWhiteSpace(departamento))
        {
            resultado["Departamento"] = departamento;
        }

        return resultado;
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
        _excelBuilder.ConfigurarColumnaInicioContenidoExportacion(2);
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
