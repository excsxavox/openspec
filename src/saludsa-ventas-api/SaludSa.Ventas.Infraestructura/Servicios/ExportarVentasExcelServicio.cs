using System.Diagnostics.CodeAnalysis;
using ClosedXML.Excel;
using Grpc.Core;
using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Grpc.Clientes;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ExcelReportes;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Helpers;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio para exportar ventas a Excel usando ClosedXML.
/// Usa el mismo diseño que los reportes: header con título, logo en celda 3C, colores corporativos, autofiltros, filtros aplicados, bordes y posicionamiento desde columna B.
/// </summary>
public class ExportarVentasExcelServicio : IExportarVentasExcelServicio
{
    private const string NombreHoja = "Ventas";
    private const int ColumnaLogo = 3;
    /// <summary>Ancho fijo del logo en píxeles (5 cm ≈ 190 px a 96 DPI). La altura se ajusta automáticamente para mantener proporción. Igual que Reportes.</summary>
    private const int LogoAnchoPx = 190;
    /// <summary>Ancho mínimo de la columna C (logo) para que se vea correctamente. Igual que Reportes.</summary>
    private const double AnchoMinimoColumnaLogo = 45;
    private const string FuenteRoboto = "Roboto";
    private const string FuenteCalibri = "Calibri";
    private const string FormatoFecha = "dd/MM/yyyy";
    private const string FormatoDecimal = "#,##0.00";
    private const string TituloReportePorDefecto = "Reporte de Ventas";
    private const string SubtituloSponsorPorDefecto = "General";
    private const string FiltroFechaVentaDesde = "Fecha venta desde";
    private const string FiltroFechaVentaHasta = "Fecha venta hasta";

    /// <summary>Fila donde empieza la cabecera (título).</summary>
    private const int FilaCabeceraInicio = 2;

    /// <summary>Color azul oscuro para encabezados de tabla (igual que reportes).</summary>
    private static readonly XLColor ColorAzulOscuro = XLColor.FromHtml("#0073cf");

    /// <summary>Color azul cabecera para títulos (igual que reportes).</summary>
    private static readonly XLColor ColorCabeceraReporte = XLColor.FromHtml("#00338D");

    /// <summary>Color celeste para fechas en la línea de período (etiqueta "Periodo:" usa <see cref="ColorCabeceraReporte"/>).</summary>
    private static readonly XLColor ColorPeriodoReporte = XLColor.FromHtml("#4472C4");

    /// <summary>Color blanco para texto en encabezados.</summary>
    private static readonly XLColor ColorBlanco = XLColor.White;

    private readonly IConfiguration? _configuration;
    private readonly IBlobStorageGrpcClient? _blobStorageGrpcClient;
    private readonly ILoggerPort? _loggerEventGrid;

    /// <summary>
    /// Constructor para inyección de dependencias. Si no se pasan configuración ni cliente BlobStorage, no se agregará logo.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public ExportarVentasExcelServicio(
        IConfiguration? configuration = null,
        IBlobStorageGrpcClient? blobStorageGrpcClient = null,
        ILoggerPort? loggerEventGrid = null)
    {
        _configuration = configuration;
        _blobStorageGrpcClient = blobStorageGrpcClient;
        _loggerEventGrid = loggerEventGrid;
    }

    public Task<Stream> GenerarExcelAsync(
        IEnumerable<VentaConClienteDto> ventas,
        IReadOnlyDictionary<string, string>? filtrosAplicados = null,
        string? tituloReporte = null,
        string? subtituloReporte = null,
        CancellationToken cancellationToken = default)
    {
        var ventasList = ventas.ToList();
        var (encabezados, esVentasCompletadas) = ObtenerEncabezadosYEsVentasCompletadas(ventasList, tituloReporte);

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add(NombreHoja);
        worksheet.ShowGridLines = false;

        var ultimaColumna = ExcelEstilosReportesHelper.ColumnaInicioContenido + encabezados.Length - 1;
        var titulo = string.IsNullOrWhiteSpace(tituloReporte) ? TituloReportePorDefecto : tituloReporte.Trim();

        var subtitulo = string.IsNullOrWhiteSpace(subtituloReporte)
            ? SubtituloSponsorPorDefecto
            : subtituloReporte.Trim();
        var periodoPartes = ConstruirPartesTextoPeriodo(filtrosAplicados);
        var filaActual = EscribirCabeceraReporte(worksheet, ultimaColumna, titulo, subtitulo, periodoPartes);

        var (filaCabeceraFin, filaDespuesCabecera) = AplicarSeccionFiltros(worksheet, filaActual, filtrosAplicados, ultimaColumna);
        filaActual = filaDespuesCabecera;

        worksheet.Row(filaActual).Height = 10;
        filaActual++;

        var filaEncabezados = filaActual;
        AgregarEncabezadosConEstiloReportes(worksheet, filaEncabezados, encabezados);
        worksheet.Row(filaEncabezados).Height = 20;
        filaActual++;

        var ultimaFilaDatos = EscribirFilasVentas(worksheet, ventasList, esVentasCompletadas, encabezados.Length, ref filaActual);

        AplicarCierreTabla(worksheet, filaEncabezados, ultimaFilaDatos, ultimaColumna, filaCabeceraFin, ventasList.Count);

        worksheet.Columns().AdjustToContents();
        AjustarAnchoColumnaLogo(worksheet);

        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        return Task.FromResult<Stream>(stream);
    }

    /// <summary>
    /// Determina los encabezados y si el layout es "ventas realizadas" (sin columna empresa; Estado, Tipo de Venta, Monto Pago)
    /// según título o IdCatEstado COMPLETADO.
    /// </summary>
    private static (string[] Encabezados, bool EsVentasCompletadas) ObtenerEncabezadosYEsVentasCompletadas(
        List<VentaConClienteDto> ventasList,
        string? tituloReporte)
    {
        var tituloIndicaRealizadas = !string.IsNullOrWhiteSpace(tituloReporte) &&
            tituloReporte!.Trim().Contains("Realizadas", StringComparison.OrdinalIgnoreCase);
        var esVentasCompletadas = ventasList.Count > 0 && (
            tituloIndicaRealizadas ||
            ventasList.All(v => string.Equals(v.IdCatEstado, "COMPLETADO", StringComparison.OrdinalIgnoreCase)));

        if (esVentasCompletadas)
        {
            return (new[]
            {
                "Grupo de producto","Producto", "Plan", "Fecha", "Sucursal", "ID Vendedor", "Nombre Vendedor",
                "ID Cliente", "Nombre Cliente", "Tipo de Venta","Tipo de Cuenta", "Estado", "Monto Pago"
            }, true);
        }

        return (new[]
        {
            "Grupo de producto", "Producto", "Plan", "Fecha", "Sucursal", "ID Vendedor",
            "Nombre Vendedor", "ID Cliente", "Nombre Cliente"
        }, false);
    }

    /// <summary>
    /// Escribe título y logo; devuelve la fila actual tras la fila del logo.
    /// </summary>
    private int EscribirCabeceraReporte(
        IXLWorksheet worksheet,
        int ultimaColumna,
        string titulo,
        string subtitulo,
        (string Etiqueta, string Fechas)? periodoPartes)
    {
        var filaActual = FilaCabeceraInicio;

        var tituloCell = worksheet.Cell(filaActual, ExcelEstilosReportesHelper.ColumnaInicioContenido);
        tituloCell.Value = titulo;
        tituloCell.Style.Font.FontName = FuenteRoboto;
        tituloCell.Style.Font.FontSize = 18;
        tituloCell.Style.Font.Bold = true;
        tituloCell.Style.Font.FontColor = ColorCabeceraReporte;
        tituloCell.Style.Fill.BackgroundColor = ColorBlanco;
        tituloCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        tituloCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        worksheet.Row(filaActual).Height = 30;

        var rangoTitulo = worksheet.Range(filaActual, ExcelEstilosReportesHelper.ColumnaInicioContenido, filaActual, ultimaColumna);
        rangoTitulo.Merge();

        filaActual++;
        var subtituloCell = worksheet.Cell(filaActual, ExcelEstilosReportesHelper.ColumnaInicioContenido);
        subtituloCell.Value = subtitulo;
        subtituloCell.Style.Font.FontName = FuenteRoboto;
        subtituloCell.Style.Font.FontSize = 12;
        subtituloCell.Style.Font.Bold = true;
        subtituloCell.Style.Font.FontColor = ColorCabeceraReporte;
        subtituloCell.Style.Fill.BackgroundColor = ColorBlanco;
        subtituloCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        subtituloCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        worksheet.Row(filaActual).Height = 20;
        var rangoSubtitulo = worksheet.Range(filaActual, ExcelEstilosReportesHelper.ColumnaInicioContenido, filaActual, ultimaColumna);
        rangoSubtitulo.Merge();
        var filaSponsor = filaActual;

        filaActual++;
        if (periodoPartes.HasValue)
        {
            var periodoCell = worksheet.Cell(filaActual, ExcelEstilosReportesHelper.ColumnaInicioContenido);
            var (etiquetaPeriodo, fechasPeriodo) = periodoPartes.Value;
            periodoCell.GetRichText()
                .AddText(etiquetaPeriodo).SetFontColor(ColorCabeceraReporte).SetBold().SetFontSize(11).SetFontName(FuenteCalibri)
                .AddText(fechasPeriodo).SetFontColor(ColorPeriodoReporte).SetBold().SetFontSize(11).SetFontName(FuenteCalibri);
            periodoCell.Style.Fill.BackgroundColor = ColorBlanco;
            periodoCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            periodoCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            worksheet.Row(filaActual).Height = 18;
            var rangoPeriodo = worksheet.Range(filaActual, ExcelEstilosReportesHelper.ColumnaInicioContenido, filaActual, ultimaColumna);
            rangoPeriodo.Merge();
            filaActual++;
        }

        const double alturaFilaLogoSegunReporte = 48.6;
        worksheet.Row(filaActual).Height = alturaFilaLogoSegunReporte;
        AgregarLogoEnCelda(worksheet, filaSponsor);
        filaActual++;
        return filaActual;
    }

    /// <summary>
    /// Devuelve etiqueta "Periodo: " (mismo color que el título) y el texto de fechas (color celeste) para formato enriquecido en Excel.
    /// </summary>
    private static (string Etiqueta, string Fechas)? ConstruirPartesTextoPeriodo(IReadOnlyDictionary<string, string>? filtrosAplicados)
    {
        if (filtrosAplicados == null || filtrosAplicados.Count == 0)
        {
            return null;
        }

        filtrosAplicados.TryGetValue(FiltroFechaVentaDesde, out var fechaDesde);
        filtrosAplicados.TryGetValue(FiltroFechaVentaHasta, out var fechaHasta);

        if (string.IsNullOrWhiteSpace(fechaDesde) && string.IsNullOrWhiteSpace(fechaHasta))
        {
            return null;
        }

        const string etiqueta = "Periodo: ";

        if (!string.IsNullOrWhiteSpace(fechaDesde) && !string.IsNullOrWhiteSpace(fechaHasta))
        {
            return (etiqueta, $"{fechaDesde} - {fechaHasta}");
        }

        if (!string.IsNullOrWhiteSpace(fechaDesde))
        {
            return (etiqueta, $"Desde {fechaDesde}");
        }

        return (etiqueta, $"Hasta {fechaHasta}");
    }

    /// <summary>
    /// Agrega la sección "Filtros aplicados" si hay filtros; devuelve (filaCabeceraFin, fila actual para continuar).
    /// </summary>
    private static (int FilaCabeceraFin, int FilaActual) AplicarSeccionFiltros(
        IXLWorksheet worksheet,
        int filaActual,
        IReadOnlyDictionary<string, string>? filtrosAplicados,
        int ultimaColumna)
    {
        var filaCabeceraFin = filaActual - 1;
        var filtrosParaSeccion = ExcluirFiltrosDePeriodo(filtrosAplicados);
        if (filtrosParaSeccion != null && filtrosParaSeccion.Count > 0)
        {
            filaCabeceraFin = ExcelEstilosReportesHelper.AgregarFiltrosAplicados(worksheet, filaActual, filtrosParaSeccion, ultimaColumna);
            filaActual = filaCabeceraFin + 2;
        }

        return (filaCabeceraFin, filaActual);
    }

    private static Dictionary<string, string>? ExcluirFiltrosDePeriodo(IReadOnlyDictionary<string, string>? filtrosAplicados)
    {
        if (filtrosAplicados == null || filtrosAplicados.Count == 0)
        {
            return null;
        }

        var filtros = filtrosAplicados
            .Where(x => !string.Equals(x.Key, FiltroFechaVentaDesde, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(x.Key, FiltroFechaVentaHasta, StringComparison.OrdinalIgnoreCase))
            .ToDictionary(x => x.Key, x => x.Value, StringComparer.OrdinalIgnoreCase);

        return filtros.Count > 0 ? filtros : null;
    }

    /// <summary>
    /// Escribe las filas de ventas y aplica bordes; devuelve la última fila con datos.
    /// </summary>
    private static int EscribirFilasVentas(
        IXLWorksheet worksheet,
        IReadOnlyList<VentaConClienteDto> ventasList,
        bool esVentasCompletadas,
        int cantidadColumnas,
        ref int filaActual)
    {
        foreach (var venta in ventasList)
        {
            if (esVentasCompletadas)
            {
                EscribirFilaVentaCompletada(worksheet, filaActual, venta);
            }
            else
            {
                EscribirFilaVentaEstandar(worksheet, filaActual, venta);
            }
            AplicarBordesFila(worksheet, filaActual, cantidadColumnas);
            filaActual++;
        }

        return filaActual - 1;
    }

    /// <summary>
    /// Aplica borde al header y autofiltros a la tabla si hay datos.
    /// </summary>
    private static void AplicarCierreTabla(
        IXLWorksheet worksheet,
        int filaEncabezados,
        int ultimaFilaDatos,
        int ultimaColumna,
        int filaCabeceraFin,
        int cantidadVentas)
    {
        if (filaCabeceraFin >= FilaCabeceraInicio)
        {
            ExcelEstilosReportesHelper.AplicarBordeHeader(worksheet, FilaCabeceraInicio, filaCabeceraFin, ultimaColumna);
        }

        if (cantidadVentas > 0 && filaEncabezados <= ultimaFilaDatos)
        {
            var rangoTabla = worksheet.Range(filaEncabezados, ExcelEstilosReportesHelper.ColumnaInicioContenido, ultimaFilaDatos, ultimaColumna);
            rangoTabla.SetAutoFilter();
        }
    }

    /// <summary>
    /// Ajusta el ancho de la columna del logo al mínimo si es necesario.
    /// </summary>
    private static void AjustarAnchoColumnaLogo(IXLWorksheet worksheet)
    {
        if (worksheet.Column(ColumnaLogo).Width < AnchoMinimoColumnaLogo)
        {
            worksheet.Column(ColumnaLogo).Width = AnchoMinimoColumnaLogo;
        }
    }

    /// <summary>
    /// Agrega encabezados con estilo de reportes (azul oscuro, texto blanco, bordes). Desde columna B.
    /// </summary>
    private static void AgregarEncabezadosConEstiloReportes(
        IXLWorksheet worksheet,
        int fila,
        string[] encabezados)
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
            cell.Style.Border.TopBorderColor = XLColor.Black;
            cell.Style.Border.BottomBorderColor = XLColor.Black;
            cell.Style.Border.LeftBorderColor = XLColor.Black;
            cell.Style.Border.RightBorderColor = XLColor.Black;
        }
    }

    /// <summary>
    /// Escribe una fila de venta completada (columnas desde B).
    /// </summary>
    private static void EscribirFilaVentaCompletada(IXLWorksheet worksheet, int fila, VentaConClienteDto venta)
    {
        var sucursal = !string.IsNullOrWhiteSpace(venta.Sucursal)
            ? venta.Sucursal
            : venta.NombreLugar ?? string.Empty;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido).Value = venta.NombreGrupoProducto ?? string.Empty;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 1).Value = venta.NombreProducto ?? string.Empty;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 2).Value = venta.NombrePlan ?? string.Empty;
        var fechaParaColumna = venta.FechaVenta ?? venta.FechaCreacion;
        EscribirFecha(worksheet, fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 3, fechaParaColumna);
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 4).Value = sucursal;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 5).Value = venta.Vendedor?.NumeroIdentificacion ?? string.Empty;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 6).Value = venta.NombreVendedor ?? string.Empty;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 7).Value = venta.Cliente?.NumeroIdentificacion ?? string.Empty;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 8).Value = venta.NombreCliente ?? string.Empty;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 9).Value = venta.TipoDeVenta ?? string.Empty;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido +10).Value = venta.TipoDeCuenta?? string.Empty;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 11).Value = venta.Estado ?? string.Empty;
        EscribirMonto(worksheet, fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 12, venta.MontoPago);
    }

    /// <summary>
    /// Escribe una fila de venta pendiente (9 columnas: Grupo de producto, Producto, Plan, Fecha, Sucursal, ID Vendedor, Nombre Vendedor, ID Cliente, Nombre Cliente).
    /// </summary>
    private static void EscribirFilaVentaEstandar(IXLWorksheet worksheet, int fila, VentaConClienteDto venta)
    {
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido).Value = venta.NombreGrupoProducto ?? string.Empty;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 1).Value = venta.NombreProducto ?? string.Empty;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 2).Value = venta.NombrePlan ?? string.Empty;
        var fechaParaColumna = venta.FechaVenta ?? venta.FechaCreacion;
        EscribirFecha(worksheet, fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 3, fechaParaColumna);
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 4).Value = venta.Sucursal ?? string.Empty;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 5).Value = venta.Vendedor?.NumeroIdentificacion ?? string.Empty;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 6).Value = venta.NombreVendedor ?? string.Empty;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 7).Value = venta.Cliente?.NumeroIdentificacion ?? string.Empty;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 8).Value = venta.NombreCliente ?? string.Empty;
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

    private static void EscribirFecha(IXLWorksheet worksheet, int fila, int columna, DateTime? fechaCreacion)
    {
        var fechaCell = worksheet.Cell(fila, columna);
        if (!fechaCreacion.HasValue || fechaCreacion.Value == DateTime.MinValue)
        {
            fechaCell.Value = string.Empty;
            return;
        }
        fechaCell.SetValue(fechaCreacion.Value);
        fechaCell.Style.DateFormat.Format = FormatoFecha;
    }

    private static void EscribirMonto(IXLWorksheet worksheet, int fila, int columna, decimal? monto)
    {
        var celda = worksheet.Cell(fila, columna);
        if (monto.HasValue)
        {
            celda.SetValue(monto.Value);
            celda.Style.NumberFormat.Format = FormatoDecimal;
        }
        else
        {
            celda.Value = string.Empty;
        }
    }

    /// <summary>
    /// Agrega el logo en la celda especificada (columna C). Obtiene la imagen desde Azure Blob Storage vía gRPC.
    /// </summary>
    private void AgregarLogoEnCelda(IXLWorksheet worksheet, int fila)
    {
        if (_configuration == null || _blobStorageGrpcClient == null)
        {
            return;
        }

        var logoUrlIzquierdo = _configuration["Exportacion:LogoUrlIzquierdo"];
        if (string.IsNullOrWhiteSpace(logoUrlIzquierdo))
        {
            return;
        }

        var sufijoHostBlob = AzureBlobUrlHelper.ObtenerSufijoHostBlobAzure(_configuration);
        var (contenedor, nombreBlob) = AzureBlobUrlHelper.ExtraerContenedorYNombreBlob(logoUrlIzquierdo, sufijoHostBlob);
        if (string.IsNullOrWhiteSpace(contenedor) || string.IsNullOrWhiteSpace(nombreBlob))
        {
            return;
        }

        try
        {
            byte[]? logoBytes = Task.Run(() => _blobStorageGrpcClient.ObtenerBlobAsync(
                contenedor,
                nombreBlob,
                nombreConexion: null,
                CancellationToken.None)).GetAwaiter().GetResult();
            if (logoBytes == null || logoBytes.Length == 0)
            {
                return;
            }

            var (pngBytes, anchoLogo, altoLogo) = RedimensionarLogoPorAnchoFijo(logoBytes, LogoAnchoPx);
            using var logoStream = new MemoryStream(pngBytes);
            var picture = worksheet.AddPicture(logoStream)
                .MoveTo(worksheet.Cell(fila, ColumnaLogo))
                .WithSize(anchoLogo, altoLogo);

            const int pixelsToEmu = 9525;
            picture.Left = picture.Left + (3 * pixelsToEmu);
            picture.Top = picture.Top + (3 * pixelsToEmu);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid?.Error("Error gRPC al obtener logo desde Blob Storage", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid?.Error("Error inesperado al insertar logo en el Excel", ex);
        }
    }

    /// <summary>
    /// Redimensiona el logo con ancho fijo (5 cm = 190 px) y altura automática para mantener la proporción.
    /// No fuerza ancho y alto a la vez para evitar deformación. Igual que Reportes.
    /// </summary>
    /// <returns>Tupla (bytes PNG, ancho en px, alto en px).</returns>
    private static (byte[] Bytes, int Ancho, int Alto) RedimensionarLogoPorAnchoFijo(byte[] imageBytes, int anchoFijoPx)
    {
        using var image = Image.Load(imageBytes);
        image.Mutate(x => x.Resize(new ResizeOptions
        {
            Size = new Size(anchoFijoPx, 10000),
            Mode = ResizeMode.Max
        }));
        var ancho = image.Width;
        var alto = image.Height;
        using var stream = new MemoryStream();
        image.SaveAsPng(stream);
        return (stream.ToArray(), ancho, alto);
    }
}
