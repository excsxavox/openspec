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

    /// <summary>Fila donde empieza la cabecera (título).</summary>
    private const int FilaCabeceraInicio = 2;

    /// <summary>Color azul oscuro para encabezados de tabla (igual que reportes).</summary>
    private static readonly XLColor ColorAzulOscuro = XLColor.FromHtml("#0073cf");

    /// <summary>Color azul cabecera para títulos (igual que reportes).</summary>
    private static readonly XLColor ColorCabeceraReporte = XLColor.FromHtml("#00338D");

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
        CancellationToken cancellationToken = default)
    {
        var ventasList = ventas.ToList();

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add(NombreHoja);
        worksheet.ShowGridLines = false;

        // Determinar layout según tipo de ventas
        // Si el título indica "Ventas Realizadas" (export con idCatEstado=COMPLETADO), usar layout con Estado, Tipo de Venta y Monto Pago.
        // No basar solo en IdCatEstado del DTO porque puede ser GUID del catálogo, no el código "COMPLETADO".
        var tituloIndicaRealizadas = !string.IsNullOrWhiteSpace(tituloReporte) &&
            tituloReporte.Trim().IndexOf("Realizadas", StringComparison.OrdinalIgnoreCase) >= 0;
        var esVentasCompletadas = ventasList.Count > 0 && (
            tituloIndicaRealizadas ||
            ventasList.All(v => string.Equals(v.IdCatEstado, "COMPLETADO", StringComparison.OrdinalIgnoreCase)));

        string[] encabezados;
        if (esVentasCompletadas)
        {
            encabezados = new[]
            {
                "Sucursal", "Producto", "Plan", "Fecha", "ID Vendedor", "Nombre Vendedor",
                "ID Asegurado", "Nombre Asegurado", "Estado", "Tipo de Venta", "Monto Pago"
            };
        }
        else
        {
            // Ventas pendientes: solo estos encabezados (sin Estado, Tipo de Venta, Monto Pago)
            encabezados = new[]
            {
                "Grupo de producto", "Producto", "Plan", "Fecha", "Sucursal", "ID Vendedor",
                "Nombre Vendedor", "ID Cliente", "Nombre Cliente"
            };
        }

        var ultimaColumna = ExcelEstilosReportesHelper.ColumnaInicioContenido + encabezados.Length - 1;
        var titulo = string.IsNullOrWhiteSpace(tituloReporte) ? TituloReportePorDefecto : tituloReporte.Trim();

        int filaActual = FilaCabeceraInicio;

        // Header: Título del reporte (fila 2, merge desde col B hasta última columna de tabla) — igual que reportes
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

        // Fila 3: Logo en columna C (3C) — altura fija 48,6 pt para el logo
        var filaLogo = filaActual;
        const double alturaFilaLogoSegunReporte = 48.6;
        worksheet.Row(filaLogo).Height = alturaFilaLogoSegunReporte;
        AgregarLogoEnCelda(worksheet, filaLogo);
        filaActual++;

        // Sección "Filtros aplicados" — usa lógica compartida de reportes (SaludSa.ExcelReportes)
        var filaCabeceraFin = filaActual - 1;
        if (filtrosAplicados != null && filtrosAplicados.Count > 0)
        {
            filaCabeceraFin = ExcelEstilosReportesHelper.AgregarFiltrosAplicados(worksheet, filaActual, filtrosAplicados, ultimaColumna);
            filaActual = filaCabeceraFin + 2; // +1 para pasar la última fila de filtros, +1 para espacio
        }

        // Espacio antes de la tabla
        worksheet.Row(filaActual).Height = 10;
        filaActual++;

        var filaEncabezados = filaActual;

        // Encabezados de tabla (desde columna B)
        AgregarEncabezadosConEstiloReportes(worksheet, filaEncabezados, encabezados);
        worksheet.Row(filaEncabezados).Height = 20;
        filaActual++;

        // Escribir datos (desde columna B)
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
            AplicarBordesFila(worksheet, filaActual, encabezados.Length);
            filaActual++;
        }

        var ultimaFilaDatos = filaActual - 1;

        // Borde que encierra el header (título + filtros) — usa lógica compartida de reportes
        if (filaCabeceraFin >= FilaCabeceraInicio)
        {
            ExcelEstilosReportesHelper.AplicarBordeHeader(worksheet, FilaCabeceraInicio, filaCabeceraFin, ultimaColumna);
        }

        // Aplicar autofiltros
        if (ventasList.Count > 0 && filaEncabezados <= ultimaFilaDatos)
        {
            var rangoTabla = worksheet.Range(filaEncabezados, ExcelEstilosReportesHelper.ColumnaInicioContenido, ultimaFilaDatos, ultimaColumna);
            rangoTabla.SetAutoFilter();
        }

        worksheet.Columns().AdjustToContents();

        // Columna C (logo): ancho mínimo para que el logo se vea correctamente — igual que Reportes
        if (worksheet.Column(ColumnaLogo).Width < AnchoMinimoColumnaLogo)
        {
            worksheet.Column(ColumnaLogo).Width = AnchoMinimoColumnaLogo;
        }

        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        return Task.FromResult<Stream>(stream);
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

        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido).Value = sucursal;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 1).Value = venta.NombreProducto ?? string.Empty;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 2).Value = venta.NombrePlan ?? string.Empty;
        var fechaParaColumna = venta.FechaVenta ?? venta.FechaCreacion;
        EscribirFecha(worksheet, fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 3, fechaParaColumna);
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 4).Value = venta.Vendedor?.NumeroIdentificacion ?? string.Empty;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 5).Value = venta.NombreVendedor ?? string.Empty;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 6).Value = venta.Cliente?.NumeroIdentificacion ?? string.Empty;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 7).Value = venta.NombreCliente ?? string.Empty;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 8).Value = venta.Estado ?? string.Empty;
        worksheet.Cell(fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 9).Value = venta.TipoDeVenta ?? string.Empty;
        EscribirMonto(worksheet, fila, ExcelEstilosReportesHelper.ColumnaInicioContenido + 10, venta.MontoPago);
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

        var (contenedor, nombreBlob) = ExtraerContenedorYNombreBlob(logoUrlIzquierdo);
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

    private static (string? contenedor, string? nombreBlob) ExtraerContenedorYNombreBlob(string url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            !uri.Host.Contains(".blob.core.windows.net", StringComparison.OrdinalIgnoreCase))
        {
            return (null, null);
        }

        var segments = uri.Segments;
        if (segments.Length < 3)
        {
            return (null, null);
        }

        var containerName = segments[1].TrimEnd('/');
        var blobName = string.Join("", segments.Skip(2)).TrimStart('/');
        blobName = Uri.UnescapeDataString(blobName);
        return (containerName, blobName);
    }
}
