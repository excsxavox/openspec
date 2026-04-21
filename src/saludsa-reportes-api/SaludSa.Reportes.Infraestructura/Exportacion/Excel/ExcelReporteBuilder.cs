using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Dynamic;
using System.Linq.Expressions;
using System.Reflection;
using Reportes.Infraestructura.Helpers;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using ClosedXML.Excel;
using Microsoft.Extensions.Configuration;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;
using SaludSa.Compartido.Grpc.Clientes;
using Grpc.Core;

namespace Reportes.Infraestructura.Exportacion.Excel;

/// <summary>
/// Builder para construir reportes en formato Excel usando ClosedXML.
/// Usa SixLabors.ImageSharp para procesar imágenes (compatible con Linux y Windows).
/// </summary>
public class ExcelReporteBuilder : IReporteBuilder
{
    /// <summary>Columna 1-based desde la que empieza el contenido del reporte (2 = B por defecto; 3 = C para detalle liquidación).</summary>
    private int _columnaInicioContenido = 2;
    /// <summary>Columna donde siempre se ubica el logo izquierdo (C).</summary>
    private const int ColumnaLogoIzquierdo = 3;

    /// <summary>Fila donde empieza la cabecera (título).</summary>
    private const int FilaCabeceraInicio = 2;

    /// <summary>Fila donde termina el bloque de cabecera (incluye título, logo, sponsor, período y filtros). Se calcula dinámicamente.</summary>
    private int _filaCabeceraFin;

    /// <summary>Fila donde empieza la tabla (encabezados de columnas). Se calcula dinámicamente después de los filtros y un espacio.</summary>
    private int _filaTablaEncabezados;

    private readonly XLWorkbook _workbook;
    private IXLWorksheet _worksheet;
    private int _filaActual;
    private int _filaEncabezadosTabla;
    private int _numeroColumnasTabla;
    private readonly XLColor _colorCabeceraReporte = XLColor.FromHtml("#00338D");
    private readonly XLColor _colorAzulClaro = XLColor.FromHtml("#4472C4");
    private readonly XLColor _colorAzulOscuro = XLColor.FromHtml("#0073cf");
    private readonly XLColor _colorBlanco = XLColor.White;
    private readonly XLColor _colorGris = XLColor.FromHtml("#808080");
    private const string FuenteRoboto = "Roboto";
    private const string FuenteCalibri = "Calibri";
    private const string FormatoFecha = "dd/MM/yyyy";
    private const string FormatoDecimal = "#,##0.00";
    private const string ValorFiltroTodos = "Todos";
    /// <summary>Celda Cantidad vacía en la fila Total impuestos del export detalle de pagos (sin guion ni cero).</summary>
    private const string TotalesDetallePagosCantidadImpuestosVacia = "";

    /// <summary>Celda Cantidad en la fila Prima total tarjetas cuando no aplica conteo (misma convención que devoluciones en cero).</summary>
    private const string TotalesDetallePagosCantidadPrimaTarjetasSinConteo = "0";
    private const string NombreHojaPorDefecto = "Reporte";
    private const string NombreHojaResumenGrupales = "Resumen de pagos";
    private const string NombreHojaDetalleGrupales = "Detalle de pagos";
    /// <summary>Ancho mínimo de la columna C (valores de filtros) para que se vea lo que quepa; el resto visible al hacer clic.</summary>
    private const double AnchoMinimoColumnaValoresFiltros = 45;
    /// <summary>Ancho fijo del logo en píxeles (5 cm ≈ 190 px a 96 DPI). La altura se ajusta automáticamente para mantener proporción.</summary>
    private const int LogoAnchoPx = 190;
    /// <summary>Margen en píxeles entre borde de celda e imagen del logo.</summary>
    private const int MargenLogoPx = 3;
    /// <summary>Margen extra (px) al ampliar la columna del logo sponsor en cabecera inset (incentivos).</summary>
    private const int MargenExtraAnchoMinimoLogoDerechoCabeceraInsetPx = 8;
    /// <summary>Columnas vacías a cada lado del bloque de contenido dentro del marco de cabecera inset (incentivos).</summary>
    private const int ColumnasPaddingExteriorBordeCabeceraInset = 1;
    /// <summary>Filas vacías arriba y abajo del bloque de cabecera inset para el borde exterior.</summary>
    private const int FilasPaddingExteriorBordeCabeceraInset = 1;
    /// <summary>Ancho mínimo (unidades Excel) de columnas solo usadas como margen del borde inset.</summary>
    private const double AnchoMinimoColumnaPaddingBordeCabeceraInset = 4.5;
    /// <summary>Alto (pt) de filas usadas solo como margen vertical del borde inset.</summary>
    private const double AlturaFilaPaddingBordeCabeceraInsetPt = 18;
    /// <summary>Margen extra (px) al forzar ancho mínimo de la columna del logo derecho en grupales.</summary>
    private const int MargenExtraAnchoMinimoLogoDerechoGrupalesPx = 24;
    /// <summary>Columna Excel E (índice 1-based) para anclar el logo derecho en grupales cuando la tabla alcanza al menos esa columna.</summary>
    private const int ColumnaAnclaLogoDerechoGrupales = 5;
    /// <summary>Factor para dejar el ancho de la columna E un 30% menor tras el ajuste mínimo del logo (0,8 × ancho).</summary>
    private const double FactorReduccionAnchoColumnaELogoDerechoGrupales = 0.7;
    /// <summary>1 px ≈ 9525 EMU (OpenXML, 96 DPI).</summary>
    private const int PixelesAEmu = 9525;
    /// <summary>Altura mínima en puntos de las filas de filtros de cabecera tras ajustar al contenido con texto ajustado.</summary>
    private const double AlturaMinimaFilaFiltrosCabeceraPt = 15;
    /// <summary>Altura máxima en puntos por fila de filtro (tope práctico en Excel para listas muy largas).</summary>
    private const double AlturaMaximaFilaFiltrosCabeceraPt = 409;
    /// <summary>Puntos de alto por línea de texto (~Roboto 11 + interlineado típico de Excel).</summary>
    private const double PuntosAlturaPorLineaFiltroCabecera = 15.75;
    /// <summary>Margen vertical extra bajo el último renglón (sin inflar filas de una sola línea).</summary>
    private const double PaddingVerticalFilaFiltroCabeceraPt = 5;
    /// <summary>Ancho aproximado en px por carácter para estimar saltos de línea en el merge.</summary>
    private const double PixelesPorCaracterTextoFiltroAprox = 5.1;
    /// <summary>Tope de caracteres por línea al estimar (columnas muy anchas por el cuerpo del reporte).</summary>
    private const int CaracteresPorLineaMaximoEstimacionFiltroCabecera = 58;
    private static readonly string[] SeparadoresParrafosTextoFiltro = ["\r\n", "\n", "\r"];

    /// <summary>Máximo de filas de datos consideradas al calcular anchos de columna (evita escanear decenas de miles de filas).</summary>
    private const int MaxFilasMuestraAjusteAncho = 2000;

    /// <summary>Cache de getters compilados por tipo y nombre de propiedad (evita GetValue por reflexión en cada celda).</summary>
    private static readonly ConcurrentDictionary<(Type Tipo, string NombrePropiedad), Delegate> CacheGettersPropiedad = new();

    /// <summary>Clasificación de formato aplicable por columna tras escritura masiva.</summary>
    private enum ClasificacionFormatoColumna
    {
        SoloFecha,
        SoloDecimal,
        Texto,
        Mixto
    }
    private DateTime? _fechaDesde;
    private DateTime? _fechaHasta;
    private string? _nombreSponsor;
    private Dictionary<string, string>? _filtrosPendientes;
    private string? _filtroGrupoProductos;
    private string? _filtroProductos;
    private string? _filtroPlan;
    private IReadOnlyList<(string Etiqueta, string Valor)>? _filtrosZonificacion;
    private byte[]? _logoSponsor;
    private bool _detallePagosGrupalesDosHojasConfigurado;
    /// <summary>Hoja secundaria <see cref="NombreHojaDetalleGrupales"/>; se asigna en <see cref="ConfigurarExportacionDetallePagosGrupalesDosHojas"/>.</summary>
    private IXLWorksheet? _hojaDetalleGrupales;
    private bool _encabezadoDetallePagosGrupales;
    /// <summary>Si es true, el logo derecho en grupales se inserta tras <see cref="ColocarLogoDerechoGrupalesSiDiferido"/> (anchos de columna ya finales).</summary>
    private bool _diferirLogoDerechoGrupales;
    /// <summary>Columna 1-based del ancla del logo Nexsa en cabecera; por defecto <see cref="ColumnaLogoIzquierdo"/> (C).</summary>
    private int _columnaAnclaLogoIzquierdoCabecera = ColumnaLogoIzquierdo;
    /// <summary>Si es true, el Nexsa se ancla en la columna siguiente al inicio del recuadro (<see cref="_columnaInicioContenido"/> + 1) y el logo derecho en la penúltima columna del bloque.</summary>
    private bool _insetLogosUnaColumnaRecuadro;
    /// <summary>Si es true, se estima y fija la altura de las filas de filtros de cabecera (merge + wrap). Solo debe activarse en export detalle liquidación; el resto de reportes conservan alturas por defecto de Excel.</summary>
    private bool _estimarAlturaFilasFiltrosCabecera;
    private Reportes.Aplicacion.DTOs.ReporteDetallePagosTotalesAgregadosDto? _totalesDetallePagos;
    private readonly ILoggerPort? _loggerEventGrid;
    private readonly IBlobStorageGrpcClient _blobStorageGrpcClient;
    private readonly IConfiguration _configuration;

    /// <summary>
    /// Crea un nuevo builder con un libro y una hoja inicial con nombre por defecto <c>Reporte</c> listos para usar.
    /// </summary>
    public ExcelReporteBuilder(ILoggerPort? loggerEventGrid, IBlobStorageGrpcClient blobStorageGrpcClient, IConfiguration configuration)
    {
        _loggerEventGrid = loggerEventGrid;
        _blobStorageGrpcClient = blobStorageGrpcClient ?? throw new ArgumentNullException(nameof(blobStorageGrpcClient));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _workbook = new XLWorkbook();
        _worksheet = _workbook.Worksheets.Add(NombreHojaPorDefecto);
        _worksheet.ShowGridLines = false;
        _filaActual = FilaCabeceraInicio + 1;
        _filaEncabezadosTabla = 0;
        _numeroColumnasTabla = 0;
        _filaCabeceraFin = 0; // Se calculará dinámicamente
        _filaTablaEncabezados = 0; // Se calculará dinámicamente
        _diferirLogoDerechoGrupales = false;
    }

    /// <summary>
    /// Agrega el encabezado del reporte con título y rango de fechas (opcional).
    /// </summary>
    public void AddHeader(string titulo, DateTime? fechaDesde = null, DateTime? fechaHasta = null)
    {
        _fechaDesde = fechaDesde;
        _fechaHasta = fechaHasta;

        // Fila 2: Título en B. El merge de B a penúltima columna y el centrado se aplican después
        // en AplicarMergeCeldas cuando se conoce el número de columnas de la tabla.
        var tituloCell = _worksheet.Cell(FilaCabeceraInicio, _columnaInicioContenido);
        tituloCell.Value = titulo;
        tituloCell.Style.Font.FontName = FuenteRoboto;
        tituloCell.Style.Font.FontSize = 18;
        tituloCell.Style.Font.Bold = true;
        tituloCell.Style.Font.FontColor = _colorCabeceraReporte;
        tituloCell.Style.Fill.BackgroundColor = _colorBlanco;
        tituloCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        tituloCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        _worksheet.Row(FilaCabeceraInicio).Height = 30;

        _filaActual = FilaCabeceraInicio + 1;
    }

    /// <summary>
    /// Agrega el nombre del sponsor en la cabecera del reporte.
    /// </summary>
    public void AddSponsorNombre(string? nombreSponsor)
    {
        _nombreSponsor = nombreSponsor;
    }

    /// <summary>
    /// Establece los filtros de grupo de productos, productos, plan y zonificación para mostrar en la fila 5 del reporte.
    /// Respeta la jerarquía: si grupoProductos es "Todos", no se mostrarán productos ni plan.
    /// Solo se muestran filas cuyo valor no sea null (filtros no enviados en la solicitud se omiten).
    /// </summary>
    /// <param name="grupoProductos">Valor del filtro de grupo de productos (null = no mostrar fila)</param>
    /// <param name="productos">Valor del filtro de productos (null = no mostrar fila)</param>
    /// <param name="plan">Valor del filtro de plan (null = no mostrar fila)</param>
    /// <param name="filtrosZonificacion">Lista de (Etiqueta, Valor) para zonificación. Si vacía, no se muestra.</param>
    public void SetFiltrosProductosYZonificacion(string? grupoProductos, string? productos, string? plan, IReadOnlyList<(string Etiqueta, string Valor)>? filtrosZonificacion)
    {
        _filtroGrupoProductos = grupoProductos;
        _filtroProductos = productos;
        _filtroPlan = PlanHelper.NormalizarPlanProducto(plan, productos);
        _filtrosZonificacion = filtrosZonificacion;
    }

    /// <summary>
    /// Agrega el logo del sponsor (opcional) para mostrar a la derecha en la cabecera.
    /// El logo izquierdo (Nexsa) se obtiene desde configuración. El logo derecho (sponsor) viene de la BD vía gRPC.
    /// </summary>
    public void AddLogo(byte[]? logo)
    {
        _logoSponsor = logo;
    }

    /// <summary>
    /// Define en qué columna se ancla el logo izquierdo (Nexsa) en la fila de cabecera.
    /// Use <paramref name="alinearConInicioContenido"/> en true para anclar el logo en la primera columna del contenido del reporte.
    /// </summary>
    /// <param name="alinearConInicioContenido">Si es true, misma columna que <see cref="ObtenerColumnaInicioContenidoExportacion"/>; si es false, columna C fija (logo Nexsa histórico).</param>
    internal void ConfigurarColumnaLogoIzquierdoCabecera(bool alinearConInicioContenido)
    {
        _columnaAnclaLogoIzquierdoCabecera = alinearConInicioContenido
            ? _columnaInicioContenido
            : ColumnaLogoIzquierdo;
    }

    /// <summary>
    /// Ancla los logos con margen interior respecto al borde del encabezado: Nexsa en la misma columna que
    /// <see cref="ConfigurarColumnaLogoIzquierdoCabecera"/> (p. ej. inicio de contenido alineado con “Perfil:”)
    /// y logo del sponsor en la penúltima columna del ancho fusionado. Restaurar a <c>false</c> en <c>finally</c> si el builder es compartido.
    /// </summary>
    /// <param name="inset">Si es true, aplica el inset; no aplica a modo Detalle Pagos Grupales.</param>
    internal void ConfigurarLogosInsetUnaColumnaRecuadro(bool inset)
    {
        _insetLogosUnaColumnaRecuadro = inset;
    }

    /// <summary>
    /// Establece la primera columna del bloque de exportación (título, filtros, tabla). Restaurar a 2 tras el reporte si el builder es scoped compartido.
    /// </summary>
    /// <param name="columna1Based">Índice 1-based de columna (p. ej. 3 = C).</param>
    internal void ConfigurarColumnaInicioContenidoExportacion(int columna1Based)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(columna1Based, 1);
        _columnaInicioContenido = columna1Based;
    }

    /// <summary>Primera columna del contenido del reporte en la hoja activa.</summary>
    internal int ObtenerColumnaInicioContenidoExportacion() => _columnaInicioContenido;

    /// <summary>
    /// Activa o desactiva el cálculo de altura de las filas de filtros en cabecera tras merge y texto ajustado.
    /// Debe quedar en <c>false</c> salvo durante el export de detalle liquidación; restaurar en <c>finally</c> si el builder es compartido.
    /// </summary>
    /// <param name="habilitar">Si es true, <see cref="AjustarAlturaFilasFiltrosCabecera"/> y <see cref="RecalcularAlturaFilasFiltrosCabecera"/> aplican la estimación; si es false, no se modifica el alto de esas filas.</param>
    internal void ConfigurarEstimacionAlturaFilasFiltrosCabecera(bool habilitar)
    {
        _estimarAlturaFilasFiltrosCabecera = habilitar;
    }

    /// <summary>
    /// Redimensiona el logo con ancho fijo (5 cm = 190 px) y altura automática para mantener la proporción.
    /// No fuerza ancho y alto a la vez para evitar deformación.
    /// </summary>
    /// <returns>Tupla (bytes PNG, ancho en px, alto en px)</returns>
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

    /// <summary>
    /// Convierte el ancho de columna de Excel (unidades de carácter) a píxeles aproximados (Calibri 11).
    /// </summary>
    private static int AnchoColumnaExcelAPixeles(double anchoColumnaExcel)
    {
        if (anchoColumnaExcel <= 0)
        {
            return 64;
        }

        var pixeles = Math.Truncate(((256 * anchoColumnaExcel + Math.Truncate(128.0 / 7)) / 256) * 7);
        return (int)pixeles;
    }

    /// <summary>
    /// Ancho visible aproximado de la columna en píxeles (para desplazar el logo derecho dentro de la celda).
    /// </summary>
    private int ObtenerAnchoColumnaEnPixeles(int numeroColumna)
    {
        return AnchoColumnaExcelAPixeles(_worksheet.Column(numeroColumna).Width);
    }

    /// <summary>
    /// Ajusta el ancho de las columnas según encabezados antes del merge, para calcular bien la posición del logo derecho en modo grupales.
    /// </summary>
    private void AjustarAnchoColumnasTablaAntesDeMerge(int columnas)
    {
        if (columnas <= 0)
        {
            return;
        }

        var ultimaCol = _columnaInicioContenido + columnas - 1;
        for (var col = _columnaInicioContenido; col <= ultimaCol; col++)
        {
            _worksheet.Column(col).AdjustToContents(_filaEncabezadosTabla, _filaEncabezadosTabla);
        }
    }

    /// <summary>
    /// Ajusta anchos de columna usando solo las filas 1..<paramref name="ultimaFilaInclusiva"/> (muestra + cabecera),
    /// evitando el coste de <see cref="IXLColumns.AdjustToContents()"/> sobre el rango completo utilizado.
    /// </summary>
    private static void AjustarAnchoColumnasHojaMuestra(IXLWorksheet hoja, int ultimaFilaInclusiva)
    {
        if (ultimaFilaInclusiva < 1)
        {
            return;
        }

        var ultimaCol = hoja.LastColumnUsed()?.ColumnNumber() ?? 1;
        for (var col = 1; col <= ultimaCol; col++)
        {
            hoja.Column(col).AdjustToContents(1, ultimaFilaInclusiva);
        }
    }

    /// <summary>
    /// Última fila a considerar en el ajuste de anchos en la hoja principal (encabezado de tabla + muestra de datos).
    /// </summary>
    private int CalcularUltimaFilaMuestraParaAjusteAnchoPrincipal(int cantidadFilasDatos)
    {
        return _filaEncabezadosTabla + Math.Min(Math.Max(0, cantidadFilasDatos), MaxFilasMuestraAjusteAncho);
    }

    private static ClasificacionFormatoColumna ClasificarFormatoColumnaPorPropiedad(PropertyInfo propiedad)
    {
        var t = Nullable.GetUnderlyingType(propiedad.PropertyType) ?? propiedad.PropertyType;
        if (t == typeof(DateTime))
        {
            return ClasificacionFormatoColumna.SoloFecha;
        }

        if (t == typeof(decimal))
        {
            return ClasificacionFormatoColumna.SoloDecimal;
        }

        if (t == typeof(string))
        {
            return ClasificacionFormatoColumna.Mixto;
        }

        return ClasificacionFormatoColumna.Texto;
    }

    private static Func<T, object?>[] CrearGettersCompilados<T>(List<PropertyInfo> propiedades)
    {
        var arr = new Func<T, object?>[propiedades.Count];
        for (var i = 0; i < propiedades.Count; i++)
        {
            arr[i] = ObtenerGetterCompiladoEnCache<T>(propiedades[i]);
        }

        return arr;
    }

    private static Func<T, object?> ObtenerGetterCompiladoEnCache<T>(PropertyInfo propiedad)
    {
        var clave = (typeof(T), propiedad.Name);
        if (CacheGettersPropiedad.TryGetValue(clave, out var delegado))
        {
            return (Func<T, object?>)delegado;
        }

        var compilado = CompilarGetterPropiedad<T>(propiedad);
        CacheGettersPropiedad[clave] = compilado;
        return compilado;
    }

    private static Func<T, object?> CompilarGetterPropiedad<T>(PropertyInfo propiedad)
    {
        var parametro = Expression.Parameter(typeof(T), "instancia");
        var cuerpo = Expression.Property(parametro, propiedad);
        var convertido = Expression.Convert(cuerpo, typeof(object));
        return Expression.Lambda<Func<T, object?>>(convertido, parametro).Compile();
    }

    /// <summary>
    /// Convierte el valor de negocio al objeto almacenado en Excel (misma semántica que <see cref="AplicarFormatoCelda"/> sin tocar estilos).
    /// </summary>
    private static object? NormalizarValorParaExcel(ClasificacionFormatoColumna clasificacion, object? valor)
    {
        if (valor is DBNull)
        {
            valor = null;
        }

        switch (clasificacion)
        {
            case ClasificacionFormatoColumna.SoloFecha:
                if (valor == null)
                {
                    return string.Empty;
                }

                if (valor is DateTime fecha)
                {
                    return fecha;
                }

                return string.Empty;
            case ClasificacionFormatoColumna.SoloDecimal:
                if (valor == null)
                {
                    return string.Empty;
                }

                if (valor is decimal dec)
                {
                    return dec;
                }

                var comoNullableDecimal = valor as decimal?;
                if (comoNullableDecimal.HasValue)
                {
                    return comoNullableDecimal.Value;
                }

                return string.Empty;
            case ClasificacionFormatoColumna.Mixto:
                return NormalizarValorMixtoString(valor);
            default:
                return valor?.ToString() ?? string.Empty;
        }
    }

    private static object? NormalizarValorMixtoString(object? valor)
    {
        if (valor == null || valor is DBNull)
        {
            return string.Empty;
        }

        if (valor is DateTime fechaDirecta)
        {
            return fechaDirecta;
        }

        var nulaFecha = valor as DateTime?;
        if (nulaFecha.HasValue)
        {
            return nulaFecha.Value;
        }

        if (valor is string texto && !string.IsNullOrWhiteSpace(texto))
        {
            var parseada = IntentarParsearFechaString(texto);
            if (parseada.HasValue)
            {
                return parseada.Value;
            }
        }

        return valor.ToString() ?? string.Empty;
    }

    private void AplicarEstiloEncabezadoColumnaTablaRango(IXLRange rangoFilaEncabezados)
    {
        // Celda por celda: asignar estilo al rango completo en ClosedXML puede fusionar celdas y dejar vacías B1:E1.
        foreach (var celda in rangoFilaEncabezados.Cells())
        {
            AplicarEstiloEncabezadoColumnaCelda(celda);
        }
    }

    private void AplicarEstiloEncabezadoColumnaCelda(IXLCell celda)
    {
        celda.Style.Font.FontName = FuenteCalibri;
        celda.Style.Font.FontSize = 11;
        celda.Style.Font.Bold = true;
        celda.Style.Font.FontColor = _colorBlanco;
        celda.Style.Fill.BackgroundColor = _colorAzulOscuro;
        celda.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        celda.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        celda.Style.Border.TopBorder = XLBorderStyleValues.Thin;
        celda.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
        celda.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
        celda.Style.Border.RightBorder = XLBorderStyleValues.Thin;
        celda.Style.Border.TopBorderColor = XLColor.Black;
        celda.Style.Border.BottomBorderColor = XLColor.Black;
        celda.Style.Border.LeftBorderColor = XLColor.Black;
        celda.Style.Border.RightBorderColor = XLColor.Black;
    }

    private void AplicarEstiloCuerpoTablaYRangosFormato(
        int filaInicioDatos,
        int filaFinDatos,
        int columnas,
        IReadOnlyList<ClasificacionFormatoColumna> clasificaciones)
    {
        AplicarEstiloCuerpoTablaYRangosFormatoEnHoja(
            _worksheet,
            filaInicioDatos,
            filaFinDatos,
            columnas,
            _columnaInicioContenido,
            clasificaciones);
    }

    private static void AplicarEstiloCuerpoTablaYRangosFormatoEnHoja(
        IXLWorksheet hoja,
        int filaInicioDatos,
        int filaFinDatos,
        int columnas,
        int colInicioContenido,
        IReadOnlyList<ClasificacionFormatoColumna> clasificaciones)
    {
        if (columnas <= 0 || filaInicioDatos > filaFinDatos)
        {
            return;
        }

        var colFin = colInicioContenido + columnas - 1;
        var rangoDatos = hoja.Range(filaInicioDatos, colInicioContenido, filaFinDatos, colFin);
        rangoDatos.Style.Font.FontName = FuenteCalibri;
        rangoDatos.Style.Font.FontSize = 10;
        rangoDatos.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        rangoDatos.Style.Border.InsideBorderColor = XLColor.Black;
        rangoDatos.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        rangoDatos.Style.Border.OutsideBorderColor = XLColor.Black;

        for (var c = 0; c < columnas; c++)
        {
            var columnaExcel = colInicioContenido + c;
            var clase = clasificaciones[c];
            if (clase == ClasificacionFormatoColumna.SoloFecha)
            {
                hoja.Range(filaInicioDatos, columnaExcel, filaFinDatos, columnaExcel).Style.DateFormat.Format = FormatoFecha;
            }
            else if (clase == ClasificacionFormatoColumna.SoloDecimal)
            {
                hoja.Range(filaInicioDatos, columnaExcel, filaFinDatos, columnaExcel).Style.NumberFormat.Format = FormatoDecimal;
            }
            else if (clase == ClasificacionFormatoColumna.Mixto)
            {
                AplicarFormatoFechaEnCeldasConTipoFecha(hoja, filaInicioDatos, filaFinDatos, columnaExcel);
            }
        }
    }

    private static void AplicarFormatoFechaEnCeldasConTipoFecha(IXLWorksheet hoja, int filaInicioDatos, int filaFinDatos, int columnaExcel)
    {
        for (var fila = filaInicioDatos; fila <= filaFinDatos; fila++)
        {
            var celda = hoja.Cell(fila, columnaExcel);
            if (celda.DataType == XLDataType.DateTime)
            {
                celda.Style.DateFormat.Format = FormatoFecha;
            }
        }
    }

    /// <summary>Escribe <paramref name="valor"/> directamente en <paramref name="celda"/> con el tipo correcto.</summary>
    private static void EscribirValorEnCelda(IXLCell celda, object? valor)
    {
        if (valor is string s) celda.Value = s;
        else if (valor is decimal d) celda.Value = d;
        else if (valor is DateTime dt) celda.Value = dt;
        else celda.Value = valor?.ToString() ?? string.Empty;
    }

    private static object? NormalizarValorDinamicoParaExcel(object? valor)
    {
        if (valor == null || valor is DBNull)
        {
            return string.Empty;
        }

        if (valor is DateTime fecha)
        {
            return fecha;
        }

        if (valor is decimal dec)
        {
            return dec;
        }

        var decNulo = valor as decimal?;
        if (decNulo.HasValue)
        {
            return decNulo.Value;
        }

        if (valor is string texto)
        {
            return NormalizarValorMixtoString(texto);
        }

        return valor.ToString() ?? string.Empty;
    }

    private static void ActualizarBanderasTipoColumnaDinamica(
        object? valorNormalizado,
        bool[] vistoValorNoVacio,
        bool[] puedeSerSoloFecha,
        bool[] puedeSerSoloDecimal,
        int indiceColumna)
    {
        if (valorNormalizado is string texto && texto.Length == 0)
        {
            return;
        }

        vistoValorNoVacio[indiceColumna] = true;

        if (valorNormalizado is DateTime)
        {
            puedeSerSoloDecimal[indiceColumna] = false;
            return;
        }

        if (valorNormalizado is decimal)
        {
            puedeSerSoloFecha[indiceColumna] = false;
            return;
        }

        puedeSerSoloFecha[indiceColumna] = false;
        puedeSerSoloDecimal[indiceColumna] = false;
    }

    private static ClasificacionFormatoColumna[] ClasificarColumnasDinamicasPostLotes(
        bool[] vistoValorNoVacio,
        bool[] puedeSerSoloFecha,
        bool[] puedeSerSoloDecimal,
        int columnas)
    {
        var resultado = new ClasificacionFormatoColumna[columnas];
        for (var c = 0; c < columnas; c++)
        {
            if (!vistoValorNoVacio[c])
            {
                resultado[c] = ClasificacionFormatoColumna.Texto;
                continue;
            }

            if (puedeSerSoloFecha[c] && !puedeSerSoloDecimal[c])
            {
                resultado[c] = ClasificacionFormatoColumna.SoloFecha;
            }
            else if (puedeSerSoloDecimal[c] && !puedeSerSoloFecha[c])
            {
                resultado[c] = ClasificacionFormatoColumna.SoloDecimal;
            }
            else if (!puedeSerSoloFecha[c] && !puedeSerSoloDecimal[c])
            {
                resultado[c] = ClasificacionFormatoColumna.Mixto;
            }
            else
            {
                resultado[c] = ClasificacionFormatoColumna.Texto;
            }
        }

        return resultado;
    }

    /// <summary>
    /// Obtiene la columna (índice 1-based) donde anclar el logo derecho del sponsor en Detalle Pagos Grupales.
    /// Si la tabla llega al menos hasta la columna E, el ancla es siempre E: con muchas columnas la &quot;penúltima&quot; sería F o antes, no E.
    /// Si la tabla termina antes de E, se usa la última columna disponible.
    /// </summary>
    /// <param name="ultimaColumna">Última columna del bloque de tabla (desde B hasta el final de datos).</param>
    /// <returns>Índice de columna para anclar el logo derecho.</returns>
    private static int ObtenerColumnaLogoDerechoGrupales(int ultimaColumna)
    {
        if (ultimaColumna >= ColumnaAnclaLogoDerechoGrupales)
        {
            return ColumnaAnclaLogoDerechoGrupales;
        }

        return ultimaColumna;
    }

    /// <inheritdoc />
    public void ActivarEncabezadoDetallePagosGrupales()
    {
        _encabezadoDetallePagosGrupales = true;
    }

    /// <summary>
    /// Agrega la tabla con los datos del reporte; las columnas se obtienen por reflexión o por columnMappings.
    /// Soporta objetos dinámicos (ExpandoObject) para columnas dinámicas desde JSON.
    /// </summary>
    public void AddTable<T>(List<T> data, Dictionary<string, string>? columnMappings = null)
    {
        if (data == null)
        {
            data = new List<T>();
        }

        // Verificar si es una lista de ExpandoObject (columnas dinámicas)
        if (data.Count > 0 && data[0] is System.Dynamic.ExpandoObject)
        {
            AddTableDinamica(data.Cast<System.Dynamic.ExpandoObject>().ToList(), columnMappings);
            return;
        }

        var propiedades = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        
        // Filtrar y ordenar propiedades según atributos ExcelColumnAttribute
        var propiedadesOrdenadas = OrdenarYFiltrarPropiedades(propiedades);
        var columnas = propiedadesOrdenadas.Count;

        // Agregar resumen con logo primero (se posicionará automáticamente)
        AgregarResumenConLogo();
        
        // Los encabezados comienzan después del espacio (calculado dinámicamente)
        _filaActual = _filaTablaEncabezados;
        AgregarEncabezados(propiedadesOrdenadas, columnMappings);
        _filaEncabezadosTabla = _filaActual;
        _numeroColumnasTabla = columnas;
        if (_encabezadoDetallePagosGrupales)
        {
            AjustarAnchoColumnasTablaAntesDeMerge(columnas);
        }

        AplicarMergeCeldas(columnas);
        
        // Aplicar borde al header (filas 2 a 6)
        AplicarBordeHeader(columnas);
        
        _worksheet.Row(_filaActual).Height = 20;
        _filaActual++;
        AgregarFilasDatos(data, propiedadesOrdenadas);
        
        // Aplicar autofiltros a las columnas de la tabla
        if (data.Count > 0)
        {
            AplicarAutofiltros();
        }
        
        var ultimaFilaMuestraAjuste = CalcularUltimaFilaMuestraParaAjusteAnchoPrincipal(data.Count);
        AjustarAnchoColumnasHojaMuestra(_worksheet, ultimaFilaMuestraAjuste);

        // Columna C (valores de filtros): ancho mínimo para que se vea lo que quepa; el resto al hacer clic en la celda
        var columnaValoresFiltros = _columnaInicioContenido + 1;
        if (_worksheet.Column(columnaValoresFiltros).Width < AnchoMinimoColumnaValoresFiltros)
        {
            _worksheet.Column(columnaValoresFiltros).Width = AnchoMinimoColumnaValoresFiltros;
        }

        RecalcularAlturaFilasFiltrosCabecera(columnas);

        ColocarLogoDerechoGrupalesSiDiferido();
    }

    /// <summary>
    /// Agrega el resumen con logo (si está disponible) y texto del resumen.
    /// Fila 2: Título, Fila 3: Logo izquierdo (Nexsa), Nombre del sponsor (centrado), Logo derecho (sponsor desde BD), Fila 4: Período.
    /// </summary>
    private void AgregarResumenConLogo()
    {
        // Fila 2: Título (ya se agregó en AddHeader)
        _worksheet.Row(FilaCabeceraInicio).Height = 30;
        
        // Fila 3: Logo izquierdo y nombre del sponsor
        var filaLogo = FilaCabeceraInicio + 1;
        const double alturaMinimaPt = 30; // ~40 px para legibilidad
        _worksheet.Row(filaLogo).Height = alturaMinimaPt;

        // Logo izquierdo: siempre se descarga desde URL fija
        var alturaLogoIzqPx = AgregarLogoEnCelda(filaLogo);
        if (alturaLogoIzqPx > 0)
        {
            var alturaPt = alturaLogoIzqPx * 72.0 / 96.0;
            _worksheet.Row(filaLogo).Height = Math.Max(alturaMinimaPt, alturaPt);
        }

        // El nombre del sponsor se agregará en AplicarMergeCeldas en la fila 3 (misma fila del logo)

        // Fila 4: Período
        var filaPeriodo = FilaCabeceraInicio + 2;
        _filaActual = filaPeriodo;
        var periodoCell = _worksheet.Cell(filaPeriodo, _columnaInicioContenido);
        var (etiquetaPeriodo, fechasPeriodo) = GenerarResumenFechasPartes();
        
        periodoCell.GetRichText()
            .AddText(etiquetaPeriodo).SetFontColor(_colorCabeceraReporte).SetBold().SetFontSize(12).SetFontName(FuenteRoboto)
            .AddText(fechasPeriodo).SetFontColor(_colorAzulClaro).SetFontSize(12).SetFontName(FuenteRoboto);
        periodoCell.Style.Fill.BackgroundColor = _colorBlanco;
        periodoCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        periodoCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        _worksheet.Row(filaPeriodo).Height = 36.6;
        
        // Fila 5 en adelante: Filtros de productos y zonificación (se expanden dinámicamente)
        int ultimaFilaFiltros = AgregarFiltrosEnFila5();
        
        // Calcular dinámicamente dónde termina el header (solo filtros, sin totales)
        _filaCabeceraFin = ultimaFilaFiltros;
        
        // Dejar espacios después del header antes de los totales
        int filaEspacioDespuesHeader = ultimaFilaFiltros + 1;
        _worksheet.Row(filaEspacioDespuesHeader).Height = 15; // Espacio después del header
        
        // Si hay totales de Detalle de Pagos, agregarlos como tabla después del header
        int ultimaFilaTotales = filaEspacioDespuesHeader;
        if (_totalesDetallePagos != null)
        {
            ultimaFilaTotales = AgregarTotalesDetallePagos(filaEspacioDespuesHeader + 1);
        }
        
        // Dejar espacios después de los totales antes del detalle
        int filaEspacioDespuesTotales = ultimaFilaTotales + 1;
        _worksheet.Row(filaEspacioDespuesTotales).Height = 15; // Espacio después de los totales
        
        // La tabla de detalle comienza después del espacio
        _filaTablaEncabezados = filaEspacioDespuesTotales + 1;
    }

    /// <summary>
    /// Agrega el logo izquierdo en la fila especificada, columna C (izquierda).
    /// Obtiene la imagen desde Azure Blob Storage usando gRPC (digitalizacion-api).
    /// </summary>
    /// <param name="fila">Fila donde se insertará el logo</param>
    /// <returns>Altura del logo en píxeles (0 si no se pudo agregar)</returns>
    private int AgregarLogoEnCelda(int fila)
    {
        var logoUrlIzquierdo = _configuration["Exportacion:LogoUrlIzquierdo"];
        if (string.IsNullOrWhiteSpace(logoUrlIzquierdo))
        {
            _loggerEventGrid?.Error("La configuración 'Exportacion:LogoUrlIzquierdo' no está definida. No se puede agregar el logo izquierdo.", null);
            return 0;
        }

        try
        {
            var (contenedor, nombreBlob) = ExtraerContenedorYNombreBlob(logoUrlIzquierdo);
            if (string.IsNullOrWhiteSpace(contenedor) || string.IsNullOrWhiteSpace(nombreBlob))
            {
                _loggerEventGrid?.Error($"No se pudo extraer contenedor y nombre del blob desde la URL. LogoUrl: {logoUrlIzquierdo}", null);
                return 0;
            }

            byte[]? logoBytes;
            try
            {
                logoBytes = Task.Run(() => _blobStorageGrpcClient.ObtenerBlobAsync(
                    contenedor,
                    nombreBlob,
                    nombreConexion: null,
                    CancellationToken.None)).GetAwaiter().GetResult();
            }
            catch (RpcException rpcEx)
            {
                _loggerEventGrid?.Error($"Error gRPC al obtener blob. StatusCode: {rpcEx.StatusCode}, Contenedor: {contenedor}, NombreBlob: {nombreBlob}", rpcEx);
                if (rpcEx.StatusCode == StatusCode.NotFound)
                {
                    _loggerEventGrid?.Warning($"Blob no encontrado en gRPC. Se continuará sin logo izquierdo.");
                }
                return 0;
            }
            catch (Exception grpcEx)
            {
                _loggerEventGrid?.Error($"Error al llamar gRPC para obtener blob: {grpcEx.Message}", grpcEx);
                return 0;
            }

            if (logoBytes == null || logoBytes.Length == 0)
            {
                _loggerEventGrid?.Warning("Logo izquierdo obtenido desde gRPC está vacío. Se continuará sin logo.");
                return 0;
            }

            var (pngBytes, anchoLogo, altoLogo) = RedimensionarLogoPorAnchoFijo(logoBytes, LogoAnchoPx);
            using var logoStream = new MemoryStream(pngBytes);

            var columnaLogoIzq = _encabezadoDetallePagosGrupales ? _columnaInicioContenido : _columnaAnclaLogoIzquierdoCabecera;

            var picture = _worksheet.AddPicture(logoStream)
                .MoveTo(_worksheet.Cell(fila, columnaLogoIzq))
                .WithSize(anchoLogo, altoLogo);

            var margenEmu = MargenLogoPx * PixelesAEmu;
            picture.Left = picture.Left + margenEmu;
            picture.Top = picture.Top + margenEmu;
            return altoLogo;
        }
        catch (System.OutOfMemoryException outOfMemEx)
        {
            _loggerEventGrid?.Error($"Error de memoria al procesar el logo izquierdo. Posible archivo muy grande.", outOfMemEx);
            return 0;
        }
        catch (Exception ex)
        {
            _loggerEventGrid?.Error($"Error al agregar el logo izquierdo al reporte Excel: {ex.Message}", ex);
            return 0;
        }
    }

    /// <summary>
    /// Agrega el logo del sponsor (derecha) en la fila y columna especificadas.
    /// Usa los bytes del logo obtenidos desde la BD (Compania.LogoUrl) vía gRPC.
    /// </summary>
    /// <param name="fila">Fila donde se insertará el logo</param>
    /// <param name="columna">Columna donde se ancla el logo</param>
    /// <param name="alinearDerechaEnCelda">Si es true (modo Detalle Pagos Grupales), desplaza la imagen a la derecha dentro de la celda.</param>
    private void AgregarLogoDerechoEnCelda(int fila, int columna, bool alinearDerechaEnCelda)
    {
        if (_logoSponsor == null || _logoSponsor.Length == 0)
        {
            return;
        }

        try
        {
            var (pngBytes, anchoLogo, altoLogo) = RedimensionarLogoPorAnchoFijo(_logoSponsor, LogoAnchoPx);
            using var logoStream = new MemoryStream(pngBytes);

            var picture = _worksheet.AddPicture(logoStream)
                .MoveTo(_worksheet.Cell(fila, columna))
                .WithSize(anchoLogo, altoLogo);

            var margenEmu = MargenLogoPx * PixelesAEmu;
            picture.Top = picture.Top + margenEmu;
            var alinearDerecha = alinearDerechaEnCelda ||
                (_insetLogosUnaColumnaRecuadro && !_encabezadoDetallePagosGrupales);
            if (alinearDerecha)
            {
                // Alinear el borde derecho del logo con el borde derecho de la columna (cabecera inset / detalle pagos grupales).
                var anchoColumnaPx = ObtenerAnchoColumnaEnPixeles(columna);
                var desplazamientoIzquierdaPx = Math.Max(
                    MargenLogoPx,
                    anchoColumnaPx - anchoLogo - MargenLogoPx);
                picture.Left = picture.Left + (desplazamientoIzquierdaPx * PixelesAEmu);
            }
            else
            {
                picture.Left = picture.Left + margenEmu;
            }
        }
        catch (System.OutOfMemoryException outOfMemEx)
        {
            _loggerEventGrid?.Error("Error de memoria al procesar el logo derecho (sponsor). Posible archivo muy grande.", outOfMemEx);
        }
        catch (Exception ex)
        {
            _loggerEventGrid?.Error($"Error al agregar el logo derecho (sponsor) al reporte Excel: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Inserta el logo derecho del modo Detalle Pagos Grupales cuando los anchos de columna ya son finales
    /// (después de <c>AdjustToContents</c> y del ancho mínimo de la columna de filtros).
    /// </summary>
    private void ColocarLogoDerechoGrupalesSiDiferido()
    {
        if (!_diferirLogoDerechoGrupales || !_encabezadoDetallePagosGrupales)
        {
            return;
        }

        _diferirLogoDerechoGrupales = false;
        if (_numeroColumnasTabla <= 0)
        {
            return;
        }

        var ultimaColumna = _numeroColumnasTabla + _columnaInicioContenido - 1;
        var columnaLogoDerecho = ObtenerColumnaLogoDerechoGrupales(ultimaColumna);
        var filaLogo = FilaCabeceraInicio + 1;
        // Título, período y borde siguen usando ultimaColumna; el dibujo del logo se ancla en columna E si la tabla llega hasta ahí.
        // No alinear a la derecha en px: la conversión ancho Excel→px suele ser mayor que el dibujo real y el logo queda
        // con el borde izquierdo ya en la columna siguiente (p. ej. ancla en E pero se ve en F).
        AsegurarAnchoMinimoColumnaParaLogoDerechoGrupales(columnaLogoDerecho);
        if (columnaLogoDerecho == ColumnaAnclaLogoDerechoGrupales)
        {
            var columnaE = _worksheet.Column(ColumnaAnclaLogoDerechoGrupales);
            columnaE.Width = Math.Max(1.0, columnaE.Width * FactorReduccionAnchoColumnaELogoDerechoGrupales);
        }

        AgregarLogoDerechoEnCelda(filaLogo, columnaLogoDerecho, alinearDerechaEnCelda: false);
    }

    /// <summary>
    /// Aumenta el ancho de la columna en unidades Excel hasta que el ancho en píxeles aproximado cubra el logo redimensionado y márgenes.
    /// </summary>
    /// <param name="numeroColumna">Índice de columna (1-based).</param>
    /// <summary>
    /// Ensancha la columna ancla del logo sponsor hasta cubrir el ancho estándar del logo (cabecera inset de incentivos).
    /// El borde del encabezado no cambia; solo la columna para que el logo de 190 px quepa sin salirse.
    /// </summary>
    private void AsegurarAnchoMinimoColumnaParaLogoDerechoCabeceraInset(int numeroColumna)
    {
        const int maxIteraciones = 150;
        const double incrementoAncho = 0.5;
        var minPx = LogoAnchoPx + (MargenLogoPx * 2) + MargenExtraAnchoMinimoLogoDerechoCabeceraInsetPx;
        var columna = _worksheet.Column(numeroColumna);
        var iteracion = 0;
        while (ObtenerAnchoColumnaEnPixeles(numeroColumna) < minPx && iteracion < maxIteraciones)
        {
            var actual = columna.Width;
            columna.Width = (actual <= 0 ? 8.43 : actual) + incrementoAncho;
            iteracion++;
        }
    }

    private void AsegurarAnchoMinimoColumnaParaLogoDerechoGrupales(int numeroColumna)
    {
        const int maxIteraciones = 150;
        const double incrementoAncho = 0.5;
        var minPx = LogoAnchoPx + MargenLogoPx * 2 + MargenExtraAnchoMinimoLogoDerechoGrupalesPx;
        var columna = _worksheet.Column(numeroColumna);
        var iteracion = 0;
        while (ObtenerAnchoColumnaEnPixeles(numeroColumna) < minPx && iteracion < maxIteraciones)
        {
            var actual = columna.Width;
            columna.Width = (actual <= 0 ? 8.43 : actual) + incrementoAncho;
            iteracion++;
        }
    }

    /// <summary>
    /// Filtra y ordena las propiedades según los atributos ExcelColumnAttribute.
    /// Las propiedades con Hidden=true se excluyen.
    /// Las propiedades se ordenan por Order (ascendente). Si no tienen Order, se mantienen al final.
    /// </summary>
    /// <param name="propiedades">Propiedades a procesar</param>
    /// <returns>Lista de propiedades filtradas y ordenadas</returns>
    private static List<PropertyInfo> OrdenarYFiltrarPropiedades(PropertyInfo[] propiedades)
    {
        var propiedadesConAtributo = propiedades
            .Select(p => new
            {
                Propiedad = p,
                Atributo = p.GetCustomAttribute<ExcelColumnAttribute>()
            })
            .Where(x => x.Atributo == null || !x.Atributo.Hidden) // Excluir propiedades ocultas
            .ToList();

        // Separar propiedades con Order y sin Order
        var conOrder = propiedadesConAtributo
            .Where(x => x.Atributo != null && x.Atributo.Order > 0)
            .OrderBy(x => x.Atributo!.Order)
            .Select(x => x.Propiedad)
            .ToList();

        var sinOrder = propiedadesConAtributo
            .Where(x => x.Atributo == null || x.Atributo.Order == 0)
            .Select(x => x.Propiedad)
            .ToList();

        // Combinar: primero las ordenadas, luego las sin orden
        return conOrder.Concat(sinOrder).ToList();
    }

    /// <summary>
    /// Agrega los encabezados de la tabla.
    /// </summary>
    /// <param name="propiedades">Propiedades a usar como encabezados (ya ordenadas y filtradas)</param>
    /// <param name="columnMappings">Mapeo personalizado de nombres de columnas</param>
    private void AgregarEncabezados(List<PropertyInfo> propiedades, Dictionary<string, string>? columnMappings)
    {
        var nombresColumnas = propiedades.Select(p => ObtenerNombreColumna(p, columnMappings));
        AgregarEncabezadosComun(nombresColumnas);
    }

    /// <summary>
    /// Aplica autofiltros a las columnas de la tabla.
    /// </summary>
    private void AplicarAutofiltros()
    {
        if (_filaEncabezadosTabla <= 0 || _numeroColumnasTabla <= 0)
        {
            return;
        }

        // La última fila con datos es la fila actual - 1 (porque _filaActual ya se incrementó después de agregar datos)
        var ultimaFilaDatos = _filaActual - 1;
        
        // Si no hay datos, no aplicar autofiltros
        if (ultimaFilaDatos < _filaEncabezadosTabla)
        {
            return;
        }

        // Crear rango desde la fila de encabezados hasta la última fila de datos
        // Columnas desde _columnaInicioContenido hasta _columnaInicioContenido + numeroColumnasTabla - 1
        var primeraColumna = _columnaInicioContenido;
        var ultimaColumna = _columnaInicioContenido + _numeroColumnasTabla - 1;
        
        var rangoTabla = _worksheet.Range(_filaEncabezadosTabla, primeraColumna, ultimaFilaDatos, ultimaColumna);
        rangoTabla.SetAutoFilter();
    }

    /// <summary>
    /// Aplica un borde alrededor del header (filas 2 a 6).
    /// </summary>
    /// <param name="columnas">Número de columnas de la tabla</param>
    private void AplicarBordeHeader(int columnas)
    {
        if (columnas <= 0)
        {
            return;
        }

        // Calcular la última columna del header (desde columna B hasta la última columna de la tabla)
        var primeraColumna = _columnaInicioContenido;
        var ultimaColumna = _columnaInicioContenido + columnas - 1;
        var filaInicioBorde = FilaCabeceraInicio;
        var filaFinBorde = _filaCabeceraFin;

        if (_insetLogosUnaColumnaRecuadro && !_encabezadoDetallePagosGrupales)
        {
            // No retroceder por debajo de la primera columna de contenido: si el reporte empieza en B,
            // el marco debe empezar en B (no en A por el padding exterior).
            primeraColumna = Math.Max(
                _columnaInicioContenido,
                primeraColumna - ColumnasPaddingExteriorBordeCabeceraInset);
            ultimaColumna += ColumnasPaddingExteriorBordeCabeceraInset;
            filaInicioBorde = Math.Max(1, filaInicioBorde - FilasPaddingExteriorBordeCabeceraInset);
            filaFinBorde += FilasPaddingExteriorBordeCabeceraInset;
        }

        // Crear rango del header (desde fila 2 hasta la última fila de filtros, calculado dinámicamente)
        var rangoHeader = _worksheet.Range(filaInicioBorde, primeraColumna, filaFinBorde, ultimaColumna);

        // Aplicar borde exterior al rango completo
        rangoHeader.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        rangoHeader.Style.Border.OutsideBorderColor = XLColor.Black;

        if (_insetLogosUnaColumnaRecuadro && !_encabezadoDetallePagosGrupales)
        {
            for (var f = filaInicioBorde; f <= filaFinBorde; f++)
            {
                if (f < FilaCabeceraInicio || f > _filaCabeceraFin)
                    _worksheet.Row(f).Height = Math.Max(_worksheet.Row(f).Height, AlturaFilaPaddingBordeCabeceraInsetPt);
            }

            var primeraColContenido = _columnaInicioContenido;
            var ultimaColContenido = _columnaInicioContenido + columnas - 1;
            for (var c = primeraColumna; c < primeraColContenido; c++)
                AsegurarAnchoMinimoColumnaPaddingBordeInset(c);
            for (var c = ultimaColContenido + 1; c <= ultimaColumna; c++)
                AsegurarAnchoMinimoColumnaPaddingBordeInset(c);
        }
    }

    private void AsegurarAnchoMinimoColumnaPaddingBordeInset(int numeroColumna)
    {
        var col = _worksheet.Column(numeroColumna);
        if (col.Width < AnchoMinimoColumnaPaddingBordeCabeceraInset)
            col.Width = AnchoMinimoColumnaPaddingBordeCabeceraInset;
    }

    /// <summary>
    /// Aplica el merge de celdas para el título, nombre del sponsor y período, y asegura el centrado.
    /// Fila 2: Título, Fila 3: Nombre del sponsor, Fila 4: Período.
    /// </summary>
    /// <param name="columnas">Número de columnas</param>
    private void AplicarMergeCeldas(int columnas)
    {
        if (columnas <= 0)
        {
            return;
        }

        var ultimaColumna = columnas + _columnaInicioContenido - 1;
        AplicarMergeRangoTitulo(ultimaColumna);

        var filaLogo = FilaCabeceraInicio + 1;
        if (_encabezadoDetallePagosGrupales)
        {
            AplicarMergeFilaSponsorModoGrupales(ultimaColumna, filaLogo);
        }
        else
        {
            AplicarMergeFilaSponsorModoEstandar(ultimaColumna, filaLogo);
        }

        AplicarMergeRangoPeriodo(ultimaColumna);
        AplicarMergeValoresFiltrosHastaUltimaColumna(ultimaColumna);
        AjustarAlturaFilasFiltrosCabecera(ultimaColumna);
    }

    /// <summary>
    /// Merge del título (fila 2) desde la columna B hasta <paramref name="ultimaColumna"/>.
    /// </summary>
    private void AplicarMergeRangoTitulo(int ultimaColumna)
    {
        var tituloCell = _worksheet.Cell(FilaCabeceraInicio, _columnaInicioContenido);
        var tituloValor = tituloCell.Value.ToString();
        if (string.IsNullOrWhiteSpace(tituloValor))
        {
            for (var col = 1; col <= ultimaColumna; col++)
            {
                var celda = _worksheet.Cell(FilaCabeceraInicio, col);
                var valor = celda.Value.ToString();
                if (!string.IsNullOrWhiteSpace(valor))
                {
                    tituloValor = valor;
                    celda.Value = string.Empty;
                    break;
                }
            }
        }

        var rangoTitulo = _worksheet.Range(FilaCabeceraInicio, _columnaInicioContenido, FilaCabeceraInicio, ultimaColumna);
        rangoTitulo.Merge();
        tituloCell.Value = tituloValor;
        rangoTitulo.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        rangoTitulo.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
    }

    /// <summary>
    /// Fila 3: modo Detalle Pagos Grupales — sponsor entre logos; logo derecho diferido.
    /// </summary>
    private void AplicarMergeFilaSponsorModoGrupales(int ultimaColumna, int filaLogo)
    {
        var columnaLogoIzquierdo = _columnaInicioContenido;
        var columnaLogoDerecho = ObtenerColumnaLogoDerechoGrupales(ultimaColumna);
        _diferirLogoDerechoGrupales = true;

        if (string.IsNullOrWhiteSpace(_nombreSponsor))
        {
            return;
        }

        var primeraColSponsor = columnaLogoIzquierdo + 1;
        var ultimaColSponsor = columnaLogoDerecho - 1;
        IXLRange rangoSponsor;
        IXLCell sponsorCell;
        if (primeraColSponsor <= ultimaColSponsor)
        {
            rangoSponsor = _worksheet.Range(filaLogo, primeraColSponsor, filaLogo, ultimaColSponsor);
            rangoSponsor.Merge();
            sponsorCell = _worksheet.Cell(filaLogo, primeraColSponsor);
        }
        else
        {
            rangoSponsor = _worksheet.Range(filaLogo, _columnaInicioContenido, filaLogo, ultimaColumna);
            rangoSponsor.Merge();
            sponsorCell = _worksheet.Cell(filaLogo, _columnaInicioContenido);
        }

        AplicarEstiloCeldaSponsor(sponsorCell);
    }

    /// <summary>
    /// Fila 3: modo estándar — logo derecho y sponsor a ancho completo.
    /// </summary>
    private void AplicarMergeFilaSponsorModoEstandar(int ultimaColumna, int filaLogo)
    {
        int columnaLogoDerecho;
        if (_insetLogosUnaColumnaRecuadro)
        {
            var penultima = ultimaColumna - 1;
            columnaLogoDerecho = penultima >= _columnaInicioContenido ? penultima : ultimaColumna;
        }
        else
        {
            columnaLogoDerecho = Math.Max(_columnaInicioContenido, ultimaColumna - 1);
        }

        if (_insetLogosUnaColumnaRecuadro && !_encabezadoDetallePagosGrupales)
            AsegurarAnchoMinimoColumnaParaLogoDerechoCabeceraInset(columnaLogoDerecho);

        AgregarLogoDerechoEnCelda(filaLogo, columnaLogoDerecho, alinearDerechaEnCelda: false);

        if (string.IsNullOrWhiteSpace(_nombreSponsor))
        {
            return;
        }

        var rangoSponsor = _worksheet.Range(filaLogo, _columnaInicioContenido, filaLogo, ultimaColumna);
        rangoSponsor.Merge();
        var sponsorCell = _worksheet.Cell(filaLogo, _columnaInicioContenido);
        AplicarEstiloCeldaSponsor(sponsorCell);
    }

    private void AplicarEstiloCeldaSponsor(IXLCell sponsorCell)
    {
        sponsorCell.Value = _nombreSponsor;
        sponsorCell.Style.Font.FontName = FuenteRoboto;
        sponsorCell.Style.Font.FontSize = 14;
        sponsorCell.Style.Font.Bold = true;
        sponsorCell.Style.Font.FontColor = _colorCabeceraReporte;
        sponsorCell.Style.Fill.BackgroundColor = _colorBlanco;
        sponsorCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        sponsorCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
    }

    /// <summary>
    /// Merge del período (fila 4).
    /// </summary>
    private void AplicarMergeRangoPeriodo(int ultimaColumna)
    {
        var filaPeriodo = FilaCabeceraInicio + 2;
        var rangoPeriodo = _worksheet.Range(filaPeriodo, _columnaInicioContenido, filaPeriodo, ultimaColumna);
        rangoPeriodo.Merge();
        rangoPeriodo.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        rangoPeriodo.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
    }

    /// <summary>
    /// Merge de valores de filtros (col C) hasta la última columna en las filas de filtros del header,
    /// con texto ajustado y alineación vertical superior para listas largas (Grupo, Producto, Plan, Sponsor).
    /// </summary>
    private void AplicarMergeValoresFiltrosHastaUltimaColumna(int ultimaColumna)
    {
        var columnaInicioValorFiltros = _columnaInicioContenido + 1;
        if (ultimaColumna <= columnaInicioValorFiltros)
        {
            return;
        }

        for (var fila = FilaCabeceraInicio + 3; fila <= _filaCabeceraFin; fila++)
        {
            var rangoValor = _worksheet.Range(fila, columnaInicioValorFiltros, fila, ultimaColumna);
            rangoValor.Merge();
            rangoValor.Style.Alignment.WrapText = true;
            rangoValor.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        }
    }

    /// <summary>
    /// Ajusta la altura de las filas de filtros de cabecera según el contenido (tras merge y wrap).
    /// <see cref="IXLRow.AdjustToContents"/> no calcula bien el alto con celdas fusionadas y texto ajustado (limitación de ClosedXML/Excel);
    /// se estima el alto en puntos a partir del ancho combinado de columnas y la longitud del texto.
    /// </summary>
    /// <param name="ultimaColumna">Última columna del bloque de cabecera (mismo ancho que el cuerpo del reporte).</param>
    private void AjustarAlturaFilasFiltrosCabecera(int ultimaColumna)
    {
        if (!_estimarAlturaFilasFiltrosCabecera)
        {
            return;
        }

        if (_filaCabeceraFin < FilaCabeceraInicio + 3)
        {
            return;
        }

        var colValor = _columnaInicioContenido + 1;
        if (ultimaColumna < colValor)
        {
            return;
        }

        for (var fila = FilaCabeceraInicio + 3; fila <= _filaCabeceraFin; fila++)
        {
            _worksheet.Cell(fila, _columnaInicioContenido).Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;

            var alturaEstimada = EstimarAlturaPuntosFilaValorFiltroFusionado(
                _worksheet,
                fila,
                colValor,
                ultimaColumna,
                AlturaMinimaFilaFiltrosCabeceraPt,
                AlturaMaximaFilaFiltrosCabeceraPt);
            _worksheet.Row(fila).Height = Math.Ceiling(alturaEstimada);
        }
    }

    /// <summary>
    /// Estima la altura en puntos de una fila cuyo valor está en celda fusionada (wrap), porque <c>AdjustToContents</c> no aplica en ese caso.
    /// </summary>
    private static double EstimarAlturaPuntosFilaValorFiltroFusionado(
        IXLWorksheet worksheet,
        int fila,
        int columnaInicioValor,
        int ultimaColumna,
        double alturaMinimaPt,
        double alturaMaximaPt)
    {
        var texto = worksheet.Cell(fila, columnaInicioValor).GetString();
        if (string.IsNullOrWhiteSpace(texto))
        {
            return alturaMinimaPt;
        }

        double anchoPixeles = 0;
        for (var c = columnaInicioValor; c <= ultimaColumna; c++)
        {
            anchoPixeles += AnchoColumnaExcelAPixeles(worksheet.Column(c).Width);
        }

        const double margenInteriorCeldaPixeles = 10;
        anchoPixeles = Math.Max(48d, anchoPixeles - margenInteriorCeldaPixeles);

        var caracteresPorLinea = Math.Max(8, (int)(anchoPixeles / PixelesPorCaracterTextoFiltroAprox));
        caracteresPorLinea = Math.Min(caracteresPorLinea, CaracteresPorLineaMaximoEstimacionFiltroCabecera);

        var lineasTotales = 0;
        foreach (var segmento in texto.Split(SeparadoresParrafosTextoFiltro, StringSplitOptions.None))
        {
            var s = segmento.TrimEnd('\r');
            if (s.Length == 0)
            {
                lineasTotales++;
                continue;
            }

            lineasTotales += Math.Max(1, (int)Math.Ceiling(s.Length / (double)caracteresPorLinea));
        }

        lineasTotales = Math.Max(1, lineasTotales);

        // Listas largas: un renglón extra de margen (sin usar factor global: Ceil(1 * k) forzaba 2 líneas en textos de una sola).
        if (lineasTotales >= 3)
        {
            lineasTotales++;
        }

        var altura = lineasTotales * PuntosAlturaPorLineaFiltroCabecera + PaddingVerticalFilaFiltroCabeceraPt;
        if (double.IsNaN(altura) || double.IsInfinity(altura))
        {
            return alturaMinimaPt;
        }

        return Math.Min(alturaMaximaPt, Math.Max(alturaMinimaPt, altura));
    }

    /// <summary>
    /// Recalcula la altura de las filas de filtros de cabecera tras fijar anchos de columna (p. ej. <c>AdjustToContents</c>),
    /// para que el texto ajustado use el ancho real del bloque.
    /// </summary>
    /// <param name="numeroColumnasAncho">Número de columnas del reporte desde la columna B.</param>
    internal void RecalcularAlturaFilasFiltrosCabecera(int numeroColumnasAncho)
    {
        if (numeroColumnasAncho <= 0)
        {
            return;
        }

        AjustarAlturaFilasFiltrosCabecera(_columnaInicioContenido + numeroColumnasAncho - 1);
    }

    /// <summary>
    /// Agrega las filas de datos con formato aplicado según el tipo (volcado por lotes y estilos por rango).
    /// </summary>
    /// <typeparam name="T">Tipo de los datos</typeparam>
    /// <param name="data">Lista de datos</param>
    /// <param name="propiedades">Propiedades a usar (ya ordenadas y filtradas)</param>
    private void AgregarFilasDatos<T>(List<T> data, List<PropertyInfo> propiedades)
    {
        EscribirTablaDatosPorLotesEnHoja(_worksheet, _columnaInicioContenido, ref _filaActual, data, propiedades);
    }

    /// <summary>
    /// Escribe el cuerpo de la tabla fila a fila usando asignación directa por celda (ClosedXML 0.104 no soporta InsertData para filas horizontales).
    /// </summary>
    private static void EscribirTablaDatosPorLotesEnHoja<T>(
        IXLWorksheet hoja,
        int colInicioContenido,
        ref int filaInicioDatos,
        List<T> data,
        List<PropertyInfo> propiedades)
    {
        var columnas = propiedades.Count;
        if (columnas == 0 || data.Count == 0)
        {
            return;
        }

        var clasificaciones = propiedades.Select(ClasificarFormatoColumnaPorPropiedad).ToArray();
        var getters = CrearGettersCompilados<T>(propiedades);
        var filaActual = filaInicioDatos;
        for (var indice = 0; indice < data.Count; indice++)
        {
            var item = data[indice];
            for (var c = 0; c < columnas; c++)
            {
                var valor = NormalizarValorParaExcel(clasificaciones[c], getters[c](item)) ?? string.Empty;
                EscribirValorEnCelda(hoja.Cell(filaActual, colInicioContenido + c), valor);
            }

            filaActual++;
        }

        var filaFinDatos = filaActual - 1;
        AplicarEstiloCuerpoTablaYRangosFormatoEnHoja(
            hoja,
            filaInicioDatos,
            filaFinDatos,
            columnas,
            colInicioContenido,
            clasificaciones);
        filaInicioDatos = filaActual;
    }

    /// <summary>
    /// Aplica el formato a una celda según el tipo de valor.
    /// Las fechas que vienen como string desde el mapping se parsean automáticamente.
    /// </summary>
    /// <param name="dataCell">Celda a formatear</param>
    /// <param name="valor">Valor a aplicar</param>
    private static void AplicarFormatoCelda(IXLCell dataCell, object? valor)
    {
        if (IntentarAplicarFormatoFecha(dataCell, valor))
            return;

        if (IntentarAplicarFormatoDecimal(dataCell, valor))
            return;

        dataCell.Value = valor?.ToString() ?? string.Empty;
    }

    /// <summary>
    /// Intenta aplicar formato de fecha a la celda si el valor es una fecha o un string parseable como fecha.
    /// </summary>
    /// <param name="dataCell">Celda a formatear</param>
    /// <param name="valor">Valor a evaluar</param>
    /// <returns>True si se aplicó formato de fecha, false en caso contrario</returns>
    private static bool IntentarAplicarFormatoFecha(IXLCell dataCell, object? valor)
    {
        if (valor is DateTime fecha)
        {
            AplicarFormatoFechaACelda(dataCell, fecha);
            return true;
        }

        var fechaNula = valor as DateTime?;
        if (fechaNula.HasValue)
        {
            AplicarFormatoFechaACelda(dataCell, fechaNula.Value);
            return true;
        }

        if (valor is string fechaStr && !string.IsNullOrWhiteSpace(fechaStr))
        {
            var fechaParseada = IntentarParsearFechaString(fechaStr);
            if (fechaParseada.HasValue)
            {
                AplicarFormatoFechaACelda(dataCell, fechaParseada.Value);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Intenta parsear un string como fecha usando múltiples formatos.
    /// </summary>
    /// <param name="fechaStr">String a parsear</param>
    /// <returns>DateTime parseado o null si no se pudo parsear</returns>
    private static DateTime? IntentarParsearFechaString(string fechaStr)
    {
        // Intentar parsear con formato exacto dd/MM/yyyy primero
        if (DateTime.TryParseExact(fechaStr, "dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var fechaParseada))
            return fechaParseada;

        // Intentar parsear con formato dd/MM/yyyy HH:mm:ss
        if (DateTime.TryParseExact(fechaStr, "dd/MM/yyyy HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var fechaConHoraParseada))
            return fechaConHoraParseada;

        // Intentar parsear con formato genérico (por si viene en otro formato desde la BD)
        if (DateTime.TryParse(fechaStr, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var fechaGenerica))
            return fechaGenerica;

        return null;
    }

    /// <summary>
    /// Aplica formato de fecha a una celda de Excel.
    /// </summary>
    /// <param name="dataCell">Celda a formatear</param>
    /// <param name="fecha">Fecha a asignar</param>
    private static void AplicarFormatoFechaACelda(IXLCell dataCell, DateTime fecha)
    {
        dataCell.Value = fecha;
        dataCell.Style.DateFormat.Format = FormatoFecha;
    }

    /// <summary>
    /// Intenta aplicar formato decimal a la celda si el valor es un decimal.
    /// </summary>
    /// <param name="dataCell">Celda a formatear</param>
    /// <param name="valor">Valor a evaluar</param>
    /// <returns>True si se aplicó formato decimal, false en caso contrario</returns>
    private static bool IntentarAplicarFormatoDecimal(IXLCell dataCell, object? valor)
    {
        if (valor is decimal decimalValor)
        {
            AplicarFormatoDecimalACelda(dataCell, decimalValor);
            return true;
        }

        var decimalNulo = valor as decimal?;
        if (decimalNulo.HasValue)
        {
            AplicarFormatoDecimalACelda(dataCell, decimalNulo.Value);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Aplica formato decimal a una celda de Excel.
    /// </summary>
    /// <param name="dataCell">Celda a formatear</param>
    /// <param name="decimalValor">Valor decimal a asignar</param>
    private static void AplicarFormatoDecimalACelda(IXLCell dataCell, decimal decimalValor)
    {
        dataCell.Value = decimalValor;
        dataCell.Style.NumberFormat.Format = FormatoDecimal;
    }

    /// <summary>
    /// Agrega una tabla con datos dinámicos (ExpandoObject) para manejar columnas dinámicas desde JSON.
    /// </summary>
    private void AddTableDinamica(List<System.Dynamic.ExpandoObject> data, Dictionary<string, string>? columnMappings = null)
    {
        if (data == null || data.Count == 0)
        {
            return;
        }

#pragma warning disable CS8619 // Nullability of reference types in value doesn't match target type
        var primerObjeto = (IDictionary<string, object>)data[0];
#pragma warning restore CS8619
        var todasLasClaves = primerObjeto.Keys.ToList();
        var columnas = todasLasClaves.Count;

        // Agregar resumen con logo primero (se posicionará automáticamente)
        // Esto agregará el nombre del sponsor en fila 3 y el período en fila 4
        AgregarResumenConLogo();
        
        // Los encabezados comienzan después del espacio (calculado dinámicamente)
        _filaActual = _filaTablaEncabezados;
        AgregarEncabezadosDinamicos(todasLasClaves, columnMappings);
        _filaEncabezadosTabla = _filaActual;
        _numeroColumnasTabla = columnas;
        if (_encabezadoDetallePagosGrupales)
        {
            AjustarAnchoColumnasTablaAntesDeMerge(columnas);
        }

        AplicarMergeCeldas(columnas);
        
        // Aplicar borde al header (filas 2 a 6)
        AplicarBordeHeader(columnas);
        
        _worksheet.Row(_filaActual).Height = 20;
        _filaActual++;
        AgregarFilasDatosDinamicos(data, todasLasClaves);
        
        // Aplicar autofiltros a las columnas de la tabla
        if (data.Count > 0)
        {
            AplicarAutofiltros();
        }
        
        var ultimaFilaMuestraAjuste = CalcularUltimaFilaMuestraParaAjusteAnchoPrincipal(data.Count);
        AjustarAnchoColumnasHojaMuestra(_worksheet, ultimaFilaMuestraAjuste);

        // Columna C (valores de filtros): ancho mínimo para que se vea lo que quepa; el resto al hacer clic
        var columnaValoresFiltros = _columnaInicioContenido + 1;
        if (_worksheet.Column(columnaValoresFiltros).Width < AnchoMinimoColumnaValoresFiltros)
        {
            _worksheet.Column(columnaValoresFiltros).Width = AnchoMinimoColumnaValoresFiltros;
        }

        RecalcularAlturaFilasFiltrosCabecera(columnas);

        ColocarLogoDerechoGrupalesSiDiferido();
    }

    /// <summary>
    /// Agrega los encabezados de la tabla para datos dinámicos.
    /// </summary>
    /// <param name="claves">Lista de claves a usar como encabezados</param>
    /// <param name="columnMappings">Mapeo personalizado de nombres de columnas</param>
    private void AgregarEncabezadosDinamicos(List<string> claves, Dictionary<string, string>? columnMappings)
    {
        var nombresColumnas = claves.Select(clave => ObtenerNombreColumnaDesdeString(clave, columnMappings));
        AgregarEncabezadosComun(nombresColumnas);
    }

    /// <summary>
    /// Método común para agregar encabezados de tabla (una fila como matriz y estilo por rango).
    /// </summary>
    /// <param name="nombresColumnas">Nombres de las columnas a agregar</param>
    private void AgregarEncabezadosComun(IEnumerable<string> nombresColumnas)
    {
        var nombres = nombresColumnas is IList<string> lista ? lista : nombresColumnas.ToList();
        if (nombres.Count == 0)
        {
            return;
        }

        for (var i = 0; i < nombres.Count; i++)
        {
            _worksheet.Cell(_filaActual, _columnaInicioContenido + i).Value = nombres[i];
        }

        var rangoEncabezadosTabla = _worksheet.Range(
            _filaActual, _columnaInicioContenido,
            _filaActual, _columnaInicioContenido + nombres.Count - 1);
        AplicarEstiloEncabezadoColumnaTablaRango(rangoEncabezadosTabla);
    }

    /// <summary>
    /// Agrega las filas de datos dinámicos con formato aplicado según el tipo (lotes + clasificación por columnas).
    /// </summary>
    /// <param name="data">Lista de datos dinámicos</param>
    /// <param name="todasLasClaves">Lista de todas las claves a procesar</param>
    private void AgregarFilasDatosDinamicos(List<System.Dynamic.ExpandoObject> data, List<string> todasLasClaves)
    {
        var columnas = todasLasClaves.Count;
        if (columnas == 0 || data.Count == 0)
        {
            return;
        }

        var vistoValorNoVacio = new bool[columnas];
        var puedeSerSoloFecha = new bool[columnas];
        var puedeSerSoloDecimal = new bool[columnas];
        for (var c = 0; c < columnas; c++)
        {
            puedeSerSoloFecha[c] = true;
            puedeSerSoloDecimal[c] = true;
        }

        var filaInicioDatos = _filaActual;
        for (var indice = 0; indice < data.Count; indice++)
        {
#pragma warning disable CS8619 // Nullability of reference types in value doesn't match target type
            var diccionario = (IDictionary<string, object>)data[indice];
#pragma warning restore CS8619
            var filaValores = new object[columnas];
            for (var c = 0; c < columnas; c++)
            {
                var clave = todasLasClaves[c];
                diccionario.TryGetValue(clave, out var crudo);
                var normalizado = NormalizarValorDinamicoParaExcel(crudo);
                filaValores[c] = normalizado ?? string.Empty;
                ActualizarBanderasTipoColumnaDinamica(
                    normalizado,
                    vistoValorNoVacio,
                    puedeSerSoloFecha,
                    puedeSerSoloDecimal,
                    c);
            }

            for (var c = 0; c < columnas; c++)
            {
                EscribirValorEnCelda(_worksheet.Cell(_filaActual, _columnaInicioContenido + c), filaValores[c]);
            }

            _filaActual++;
        }

        var filaFinDatos = _filaActual - 1;
        var clasificaciones = ClasificarColumnasDinamicasPostLotes(
            vistoValorNoVacio,
            puedeSerSoloFecha,
            puedeSerSoloDecimal,
            columnas);
        AplicarEstiloCuerpoTablaYRangosFormato(filaInicioDatos, filaFinDatos, columnas, clasificaciones);
    }

    /// <summary>
    /// Agrega los filtros aplicados al reporte.
    /// Se muestran después del resumen y antes de la tabla.
    /// Si se llama antes de AddTable, los filtros se guardan y se mostrarán después del resumen.
    /// </summary>
    /// <param name="filtros">Diccionario con los filtros aplicados (nombre del filtro, valor)</param>
    public void AddFiltros(Dictionary<string, string> filtros)
    {
        if (filtros == null || filtros.Count == 0)
        {
            return;
        }

        // Si aún no se ha agregado el resumen, guardar los filtros para agregarlos después
        // Esto permite llamar AddFiltros antes de AddTable
        if (_filtrosPendientes == null)
        {
            _filtrosPendientes = filtros;
            return;
        }

        // Si ya hay filtros pendientes o se llama después del resumen, agregar directamente
        AgregarFiltrosEnFila(filtros);
    }

    /// <summary>
    /// Agrega los filtros en la fila actual.
    /// </summary>
    private void AgregarFiltrosEnFila(Dictionary<string, string> filtros)
    {
        // Espacio antes de los filtros
        _filaActual++;

        // Agregar título de sección de filtros
        var tituloFiltrosCell = _worksheet.Cell(_filaActual, _columnaInicioContenido);
        tituloFiltrosCell.Value = "Filtros aplicados:";
        tituloFiltrosCell.Style.Font.FontName = FuenteRoboto;
        tituloFiltrosCell.Style.Font.Bold = true;
        tituloFiltrosCell.Style.Font.FontSize = 11;
        tituloFiltrosCell.Style.Font.FontColor = _colorCabeceraReporte;
        _worksheet.Row(_filaActual).Height = 18;
        _filaActual++;

        // Agregar cada filtro en una fila
        foreach (var filtro in filtros.OrderBy(f => f.Key))
        {
            var nombreFiltro = FormatearNombreFiltro(filtro.Key);
            var valorFiltro = filtro.Value;

            var nombreCell = _worksheet.Cell(_filaActual, _columnaInicioContenido);
            nombreCell.Value = $"{nombreFiltro}:";
            nombreCell.Style.Font.FontName = FuenteRoboto;
            nombreCell.Style.Font.Bold = true;
            nombreCell.Style.Font.FontSize = 11;
            nombreCell.Style.Font.FontColor = _colorCabeceraReporte;
            nombreCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

            var valorCell = _worksheet.Cell(_filaActual, _columnaInicioContenido + 1);
            valorCell.Value = valorFiltro;
            valorCell.Style.Font.FontName = FuenteRoboto;
            valorCell.Style.Font.FontSize = 11;
            valorCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

            _worksheet.Row(_filaActual).Height = 16;
            _filaActual++;
        }

        // Espacio después de los filtros
        _filaActual++;
    }

    /// <summary>
    /// Agrega los filtros en una sola columna vertical: Grupo de Producto, Producto, Plan y zonificación (Región, Zona, etc.) hacia abajo.
    /// Respeta la jerarquía: si grupoProductos es "Todos", no se muestran productos ni plan.
    /// Solo se muestran filas de filtros que vengan en la solicitud (valor no null); si no viene, se omite la fila.
    /// </summary>
    /// <returns>La última fila utilizada para los filtros</returns>
    private int AgregarFiltrosEnFila5()
    {
        const int filaInicio = 5;
        var columnaFiltros = _columnaInicioContenido;

        int filaActual = filaInicio;

        // Verificar si grupoProductos es "Todos" para aplicar jerarquía
        bool esGrupoProductosTodos = !string.IsNullOrWhiteSpace(_filtroGrupoProductos) &&
                                     _filtroGrupoProductos.Equals(ValorFiltroTodos, StringComparison.OrdinalIgnoreCase);

        // UNA SOLA COLUMNA: Solo agregar filtros que vengan en la solicitud (valor no null)
        if (_filtroGrupoProductos != null)
        {
            AgregarFiltroVertical(filaActual++, columnaFiltros, "Grupo de Producto:", _filtroGrupoProductos);
        }

        if (!esGrupoProductosTodos)
        {
            bool esProductosTodos = !string.IsNullOrWhiteSpace(_filtroProductos) &&
                                    _filtroProductos.Equals(ValorFiltroTodos, StringComparison.OrdinalIgnoreCase);

            if (_filtroProductos != null && !esProductosTodos)
            {
                AgregarFiltroVertical(filaActual++, columnaFiltros, "Producto:", _filtroProductos);
            }

            bool esPlanTodos = !string.IsNullOrWhiteSpace(_filtroPlan) &&
                               _filtroPlan.Equals(ValorFiltroTodos, StringComparison.OrdinalIgnoreCase);

            if (_filtroPlan != null && !esPlanTodos)
            {
                AgregarFiltroVertical(filaActual++, columnaFiltros, "Plan:", _filtroPlan);
            }
        }

        if (_filtrosZonificacion != null && _filtrosZonificacion.Count > 0)
        {
            foreach (var (etiqueta, valor) in _filtrosZonificacion)
            {
                AgregarFiltroVertical(filaActual++, columnaFiltros, $"{etiqueta}:", valor);
            }
        }

        // La altura de cada fila se define tras el merge en <see cref="AjustarAlturaFilasFiltrosCabecera"/> (texto ajustado).
        return filaActual - 1;
    }

    /// <summary>
    /// Agrega un filtro individual en la fila y columna especificadas (vertical, hacia abajo).
    /// </summary>
    /// <param name="fila">Fila donde se agregará el filtro</param>
    /// <param name="columna">Columna donde se agregará el filtro (etiqueta)</param>
    /// <param name="etiqueta">Etiqueta del filtro (ej: "Producto:")</param>
    /// <param name="valor">Valor del filtro (si es null o vacío, se mostrará "Todos")</param>
    private void AgregarFiltroVertical(int fila, int columna, string etiqueta, string? valor)
    {
        // Etiqueta del filtro (Nombre filtros: 11px Roboto)
        var labelCell = _worksheet.Cell(fila, columna);
        labelCell.Value = etiqueta;
        labelCell.Style.Font.FontName = FuenteRoboto;
        labelCell.Style.Font.FontSize = 11;
        labelCell.Style.Font.Bold = true;
        labelCell.Style.Font.FontColor = _colorCabeceraReporte;
        labelCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        labelCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;

        // Valor del filtro (11px Roboto): WrapText + merge hasta última columna en AplicarMergeValoresFiltrosHastaUltimaColumna.
        var valorMostrar = string.IsNullOrWhiteSpace(valor) ? "Todos" : valor;
        var valueCell = _worksheet.Cell(fila, columna + 1);
        valueCell.Value = valorMostrar;
        valueCell.Style.Font.FontName = FuenteRoboto;
        valueCell.Style.Font.FontSize = 11;
        valueCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        valueCell.Style.Alignment.WrapText = true;
        valueCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
    }

    /// <summary>
    /// Agrega la sección de totales del Reporte de Detalle de Pagos después de los filtros.
    /// Formato: "Total N° de cobros período: 36200 Valor: $567137.74"
    /// </summary>
    /// <param name="filaInicio">Fila donde comenzar a agregar los totales</param>
    /// <returns>Última fila utilizada para los totales</returns>
    /// <summary>
    /// Agrega los totales de Detalle de Pagos como una tabla con encabezados (Concepto, Cantidad, Valor).
    /// </summary>
    /// <param name="filaInicio">Fila donde comienza la tabla de totales</param>
    /// <returns>Última fila usada por la tabla de totales</returns>
    private int AgregarTotalesDetallePagos(int filaInicio)
    {
        if (_totalesDetallePagos == null)
        {
            return filaInicio - 1;
        }

        var columnaConcepto = _columnaInicioContenido;
        var columnaCantidad = _columnaInicioContenido + 1;
        var columnaValor = _columnaInicioContenido + 2;
        const int alturaFilaEncabezado = 20;
        const int alturaFilaDatos = 18;

        // Formatear valores monetarios
        string FormatearValor(decimal valor) => $"${valor:N2}";

        int filaActual = filaInicio;

        // Agregar título de la tabla de totales
        var tituloCell = _worksheet.Cell(filaActual, columnaConcepto);
        tituloCell.Value = "Totales";
        tituloCell.Style.Font.FontName = FuenteRoboto;
        tituloCell.Style.Font.Bold = true;
        tituloCell.Style.Font.FontSize = 12;
        tituloCell.Style.Font.FontColor = _colorCabeceraReporte;
        _worksheet.Row(filaActual).Height = alturaFilaEncabezado;
        filaActual++;

        // Agregar encabezados de la tabla
        var encabezadoConcepto = _worksheet.Cell(filaActual, columnaConcepto);
        encabezadoConcepto.Value = "Concepto";
        AplicarEstiloEncabezado(encabezadoConcepto);

        var encabezadoCantidad = _worksheet.Cell(filaActual, columnaCantidad);
        encabezadoCantidad.Value = "Cantidad";
        AplicarEstiloEncabezado(encabezadoCantidad);

        var encabezadoValor = _worksheet.Cell(filaActual, columnaValor);
        encabezadoValor.Value = "Valor";
        AplicarEstiloEncabezado(encabezadoValor);

        _worksheet.Row(filaActual).Height = alturaFilaEncabezado;
        filaActual++;

        // Agregar filas de datos
        // Total N° de cobros período
        AgregarFilaTotal(filaActual++, (columnaConcepto, columnaCantidad, columnaValor),
            "Total N° de cobros período",
            _totalesDetallePagos.TotalCobrosPeriodoCantidad.ToString(),
            FormatearValor(_totalesDetallePagos.TotalCobrosPeriodoValor),
            alturaFilaDatos);

        // Total N° de cobros cuentas
        AgregarFilaTotal(filaActual++, (columnaConcepto, columnaCantidad, columnaValor),
            "Total N° de cobros cuentas",
            _totalesDetallePagos.TotalCobrosCuentasCantidad.ToString(),
            FormatearValor(_totalesDetallePagos.TotalCobrosCuentasValor),
            alturaFilaDatos);

        // Total N° de cobros tarjetas
        AgregarFilaTotal(filaActual++, (columnaConcepto, columnaCantidad, columnaValor),
            "Total N° de cobros tarjetas",
            _totalesDetallePagos.TotalCobrosTarjetasCantidad.ToString(),
            FormatearValor(_totalesDetallePagos.TotalCobrosTarjetasValor),
            alturaFilaDatos);

        // Total impuestos: solo valor; columna Cantidad vacía (sin "-", sin "0")
        AgregarFilaTotal(filaActual++, (columnaConcepto, columnaCantidad, columnaValor),
            "Total impuestos",
            TotalesDetallePagosCantidadImpuestosVacia,
            FormatearValor(_totalesDetallePagos.TotalImpuestosValor),
            alturaFilaDatos);

        // Prima total tarjetas: Cantidad "0" en lugar de guion cuando no aplica conteo
        AgregarFilaTotal(filaActual++, (columnaConcepto, columnaCantidad, columnaValor),
            "Prima total tarjetas",
            TotalesDetallePagosCantidadPrimaTarjetasSinConteo,
            FormatearValor(_totalesDetallePagos.PrimaTotalTarjetasValor),
            alturaFilaDatos);

        // Total devoluciones N° de cobros
        AgregarFilaTotal(filaActual++, (columnaConcepto, columnaCantidad, columnaValor),
            "Total devoluciones N° de cobros",
            _totalesDetallePagos.TotalDevolucionesCantidad.ToString(),
            FormatearValor(_totalesDetallePagos.TotalDevolucionesValor),
            alturaFilaDatos);

        int ultimaFilaUsada = filaActual - 1;

        // Aplicar bordes a toda la tabla (encabezados + datos)
        int filaEncabezados = filaInicio + 1; // Fila después del título
        for (int fila = filaEncabezados; fila <= ultimaFilaUsada; fila++)
        {
            for (int col = columnaConcepto; col <= columnaValor; col++)
            {
                var cell = _worksheet.Cell(fila, col);
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.OutsideBorderColor = XLColor.Black;
                cell.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.InsideBorderColor = XLColor.Black;
            }
        }

        return ultimaFilaUsada;
    }

    /// <summary>
    /// Agrega una fila de total con formato aplicado.
    /// </summary>
    private void AgregarFilaTotal(int fila, (int Concepto, int Cantidad, int Valor) columnas,
        string concepto, string cantidad, string valor, int alturaFila)
    {
        var conceptoCell = _worksheet.Cell(fila, columnas.Concepto);
        conceptoCell.Value = concepto;
        conceptoCell.Style.Font.FontName = FuenteRoboto;
        conceptoCell.Style.Font.FontSize = 10;
        conceptoCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

        var cantidadCell = _worksheet.Cell(fila, columnas.Cantidad);
        cantidadCell.Value = cantidad;
        cantidadCell.Style.Font.FontName = FuenteCalibri;
        cantidadCell.Style.Font.FontSize = 10;
        cantidadCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

        var valorCell = _worksheet.Cell(fila, columnas.Valor);
        valorCell.Value = valor;
        valorCell.Style.Font.FontName = FuenteCalibri;
        valorCell.Style.Font.FontSize = 10;
        valorCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

        _worksheet.Row(fila).Height = alturaFila;
    }

    /// <summary>
    /// Aplica el estilo de encabezado a una celda.
    /// </summary>
    private void AplicarEstiloEncabezado(IXLCell cell)
    {
        cell.Style.Font.FontName = FuenteRoboto;
        cell.Style.Font.Bold = true;
        cell.Style.Font.FontSize = 11;
        cell.Style.Font.FontColor = _colorBlanco;
        cell.Style.Fill.BackgroundColor = _colorCabeceraReporte;
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
    }

    /// <summary>
    /// Formatea el nombre del filtro para mostrarlo de manera legible.
    /// Convierte camelCase a formato legible (ej: "fechaDesde" -> "Fecha Desde").
    /// </summary>
    private static string FormatearNombreFiltro(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            return nombre;
        }

        // Usar el método del proyecto compartido para conversión automática
        return FormatoTexto.ConvertirAFormatoEncabezado(nombre);
    }

    /// <summary>
    /// Agrega un mensaje cuando no hay datos (texto en lugar de la tabla).
    /// </summary>
    public void AddMensajeSinDatos(string mensaje)
    {
        // Este método se llama después de AddTable cuando no hay datos
        // AddTable ya agregó los encabezados, solo necesitamos agregar el mensaje
        // Obtener el número de columnas de la última fila de encabezados
        var ultimaFilaConDatos = _worksheet.LastRowUsed();
        var columnasTotales = ultimaFilaConDatos?.LastCellUsed()?.Address.ColumnNumber ?? 14;

        // Agregar mensaje en la siguiente fila (desde columna B)
        var mensajeCell = _worksheet.Cell(_filaActual, _columnaInicioContenido);
        mensajeCell.Value = mensaje;
        mensajeCell.Style.Font.FontColor = _colorGris;
        mensajeCell.Style.Font.Italic = true;
        mensajeCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        mensajeCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        
        // Merge para el mensaje (desde columna B)
        var columnaFin = Math.Max(columnasTotales, _columnaInicioContenido);
        _worksheet.Range(_filaActual, _columnaInicioContenido, _filaActual, columnaFin).Merge();
        
        _filaActual++;
    }

    /// <summary>
    /// Agrega la sección de totales del Reporte de Detalle de Pagos después de los filtros y antes de la tabla de detalle.
    /// </summary>
    /// <param name="totales">DTO con los totales agregados del reporte</param>
    public void AddTotalesDetallePagos(Reportes.Aplicacion.DTOs.ReporteDetallePagosTotalesAgregadosDto totales)
    {
        _totalesDetallePagos = totales;
    }

    /// <summary>
    /// Dibuja la cabecera estándar de exportación (logos Nexsa y sponsor, título fusionado, período, filtros y borde)
    /// igual que <c>ventas/exportar</c>, sin agregar tabla de datos.
    /// Debe llamarse después de <see cref="AddHeader"/>, <see cref="AddLogo"/>, <see cref="AddSponsorNombre"/> y
    /// <see cref="SetFiltrosProductosYZonificacion"/>.
    /// </summary>
    /// <param name="numeroColumnasAncho">Número de columnas del cuerpo del reporte (p. ej. 7) para fusiones y borde del encabezado.</param>
    /// <returns>Fila 1-based donde debe comenzar el contenido adicional (tras el espacio posterior a los filtros).</returns>
    internal int PrepararCabeceraEstandarSinTabla(int numeroColumnasAncho)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(numeroColumnasAncho);

        AgregarResumenConLogo();
        AplicarMergeCeldas(numeroColumnasAncho);
        AplicarBordeHeader(numeroColumnasAncho);
        _filaActual = _filaTablaEncabezados;
        return _filaTablaEncabezados;
    }

    /// <summary>
    /// Hoja activa del libro en construcción (contenido personalizado tras <see cref="PrepararCabeceraEstandarSinTabla"/>).
    /// </summary>
    internal IXLWorksheet ObtenerHojaActivaParaContenidoAdicional() => _worksheet;

    /// <summary>
    /// Asigna el nombre visible a la hoja que se está editando (p. ej. "Consolidado" en exportaciones multi-hoja).
    /// </summary>
    /// <param name="nombreHoja">Nombre de la pestaña (válido para Excel).</param>
    internal void RenombrarHojaActiva(string nombreHoja)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nombreHoja);
        _worksheet.Name = nombreHoja;
    }

    /// <summary>
    /// Crea una nueva hoja en el libro, la activa para siguientes llamadas y reinicia el estado de filas de cabecera/tabla.
    /// </summary>
    /// <param name="nombreHoja">Nombre de la pestaña (debe ser único en el libro y cumplir reglas de Excel).</param>
    internal void AgregarNuevaHoja(string nombreHoja)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nombreHoja);
        _worksheet = _workbook.Worksheets.Add(nombreHoja);
        _worksheet.ShowGridLines = false;
        ReiniciarEstadoLayoutParaNuevaHoja();
    }

    /// <summary>
    /// Restablece cursores y metadatos usados por <see cref="PrepararCabeceraEstandarSinTabla"/> al agregar una hoja nueva.
    /// </summary>
    private void ReiniciarEstadoLayoutParaNuevaHoja()
    {
        _filaActual = FilaCabeceraInicio + 1;
        _filaEncabezadosTabla = 0;
        _numeroColumnasTabla = 0;
        _filaCabeceraFin = 0;
        _filaTablaEncabezados = 0;
        _totalesDetallePagos = null;
        _insetLogosUnaColumnaRecuadro = false;
    }

    /// <summary>
    /// Renombra la hoja principal a <c>Resumen de pagos</c> y crea la hoja <c>Detalle de pagos</c> para el detalle por titular.
    /// </summary>
    public void ConfigurarExportacionDetallePagosGrupalesDosHojas()
    {
        if (_detallePagosGrupalesDosHojasConfigurado)
        {
            return;
        }

        _detallePagosGrupalesDosHojasConfigurado = true;
        _worksheet.Name = NombreHojaResumenGrupales;

        var hojaDetalle = _workbook.Worksheets.Add(NombreHojaDetalleGrupales);
        hojaDetalle.ShowGridLines = false;
        _hojaDetalleGrupales = hojaDetalle;
    }

    /// <inheritdoc />
    public void AgregarTablaDetallePagosGrupalesSegundaHoja(
        List<ReporteDetallePagosGrupalesDetalleFilaDto> data,
        Dictionary<string, string>? columnMappings = null)
    {
        if (_hojaDetalleGrupales == null)
        {
            throw new InvalidOperationException(
                "La segunda hoja de Detalle de Pagos Grupales no está configurada. Invoque ConfigurarExportacionDetallePagosGrupalesDosHojas antes de agregar la tabla de detalle.");
        }

        var lista = data ?? new List<ReporteDetallePagosGrupalesDetalleFilaDto>();
        var propiedades = typeof(ReporteDetallePagosGrupalesDetalleFilaDto).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var ordenadas = OrdenarYFiltrarPropiedades(propiedades);
        const int filaEncabezados = 1;
        if (ordenadas.Count > 0)
        {
            for (var i = 0; i < ordenadas.Count; i++)
            {
                _hojaDetalleGrupales.Cell(filaEncabezados, 1 + i).Value = ObtenerNombreColumna(ordenadas[i], columnMappings);
            }

            var rangoEncabezados = _hojaDetalleGrupales.Range(
                filaEncabezados, 1,
                filaEncabezados, ordenadas.Count);
            AplicarEstiloEncabezadoColumnaTablaRango(rangoEncabezados);
        }

        var filaDatosInicio = filaEncabezados + 1;
        EscribirTablaDatosPorLotesEnHoja(_hojaDetalleGrupales, 1, ref filaDatosInicio, lista, ordenadas);

        if (lista.Count > 0 && ordenadas.Count > 0)
        {
            _hojaDetalleGrupales.Range(filaEncabezados, 1, filaDatosInicio - 1, ordenadas.Count).SetAutoFilter();
        }

        var ultimaFilaMuestraAjuste = filaEncabezados + Math.Min(lista.Count, MaxFilasMuestraAjusteAncho);
        AjustarAnchoColumnasHojaMuestra(_hojaDetalleGrupales, ultimaFilaMuestraAjuste);
    }

    /// <summary>
    /// Construye y retorna el documento Excel en bytes.
    /// </summary>
    /// <returns>Documento Excel en bytes</returns>
    public byte[] Build()
    {
        using var stream = new MemoryStream();
        _workbook.SaveAs(stream);
        return stream.ToArray();
    }

    /// <summary>
    /// Genera el resumen de fechas separado en etiqueta ("Periodo: ") y valor (fechas), para aplicar estilos distintos.
    /// </summary>
    private (string Etiqueta, string Fechas) GenerarResumenFechasPartes()
    {
        const string etiqueta = "Periodo: ";
        if (_fechaDesde.HasValue && _fechaHasta.HasValue)
        {
            return (etiqueta, $"{_fechaDesde.Value:dd/MM/yyyy} al {_fechaHasta.Value:dd/MM/yyyy}");
        }
        if (_fechaDesde.HasValue)
        {
            return (etiqueta, $"desde {_fechaDesde.Value:dd/MM/yyyy}");
        }
        if (_fechaHasta.HasValue)
        {
            return (etiqueta, $"hasta {_fechaHasta.Value:dd/MM/yyyy}");
        }
        return (etiqueta, "—");
    }

    /// <summary>
    /// Obtiene el nombre de la columna para el header del Excel.
    /// Prioridad: 1) columnMappings, 2) Atributo ExcelColumnAttribute.Name, 3) Conversión automática.
    /// </summary>
    /// <param name="propiedad">Propiedad de la cual obtener el nombre de columna</param>
    /// <param name="columnMappings">Mapeo personalizado de nombres de columnas</param>
    /// <returns>Nombre de la columna para el header</returns>
    private static string ObtenerNombreColumna(PropertyInfo propiedad, Dictionary<string, string>? columnMappings)
    {
        // 1. PRIORIDAD MÁXIMA: Si hay mapeo personalizado en el request, usarlo
        if (columnMappings != null && columnMappings.TryGetValue(propiedad.Name, out var mappedName))
        {
            return mappedName;
        }

        // 2. SEGUNDA PRIORIDAD: Atributo ExcelColumnAttribute con Name definido
        var excelAttr = propiedad.GetCustomAttribute<ExcelColumnAttribute>();
        if (excelAttr != null && !string.IsNullOrWhiteSpace(excelAttr.Name))
        {
            return excelAttr.Name;
        }

        // 2b. Casos explícitos para encabezados con punto después de NUM
        if (string.Equals(propiedad.Name, "NumDiasAseguradora", StringComparison.Ordinal))
            return "NUM. DIAS ASEGURADORA";
        if (string.Equals(propiedad.Name, "NumeroLiquidacion", StringComparison.Ordinal))
            return "NUM. LIQUIDACIÓN";

        // 3. ÚLTIMA PRIORIDAD: Conversión automática usando FormatoTexto
        var resultado = FormatoTexto.ConvertirAFormatoEncabezado(propiedad.Name);
        return AplicarFormatoId(resultado);
    }

    /// <summary>
    /// Obtiene el nombre de la columna para el header del Excel desde un string (para columnas dinámicas).
    /// Prioridad: 1) columnMappings, 2) Casos especiales hardcodeados, 3) Conversión automática.
    /// </summary>
    /// <param name="nombrePropiedad">Nombre de la propiedad como string</param>
    /// <param name="columnMappings">Mapeo personalizado de nombres de columnas</param>
    /// <returns>Nombre de la columna para el header</returns>
    private static string ObtenerNombreColumnaDesdeString(string nombrePropiedad, Dictionary<string, string>? columnMappings)
    {
        // 1. PRIORIDAD MÁXIMA: Si hay mapeo personalizado en el request, usarlo
        if (columnMappings != null && columnMappings.TryGetValue(nombrePropiedad, out var mappedName))
        {
            return mappedName;
        }

        // 2. SEGUNDA PRIORIDAD: Casos especiales hardcodeados (solo para columnas dinámicas o casos que no pueden generarse automáticamente)
        var mapeoEspecifico = nombrePropiedad switch
        {
            // Casos especiales que no pueden generarse automáticamente
            "NumeroCertificado" => "NUM. CERTIFICADO", // Requiere punto después de NUM (solo si no tiene atributo ExcelColumn)
            "NumDiasAseguradora" => "NUM. DIAS ASEGURADORA",
            "NumeroLiquidacion" => "NUM. LIQUIDACIÓN",
            
            // Columnas dinámicas de JSON (no tienen atributos ExcelColumn)
            "DescripcionJson" => "ZONIFICACIÓN",
            "IdJson" => "ZONIFICACIÓN", // Mantener compatibilidad por si acaso
            
            // NOTA: Los casos especiales para ReporteCancelacionesItemDto ya no son necesarios
            // porque ahora se usan los atributos ExcelColumn definidos en el DTO.
            // Se mantienen solo para compatibilidad con código legacy si existe.
            
            _ => null
        };

        if (mapeoEspecifico != null)
        {
            return mapeoEspecifico;
        }

        // 3. ÚLTIMA PRIORIDAD: Conversión automática usando FormatoTexto
        var resultado = FormatoTexto.ConvertirAFormatoEncabezado(nombrePropiedad);
        return AplicarFormatoId(resultado);
    }

    /// <summary>
    /// Aplica el formato especial para campos que empiezan con "ID", convirtiéndolos a "ID.".
    /// </summary>
    /// <param name="texto">Texto a formatear</param>
    /// <returns>Texto con formato aplicado</returns>
    private static string AplicarFormatoId(string texto)
    {
        if (texto.StartsWith("ID ", StringComparison.Ordinal))
        {
            return string.Concat("ID.", texto.AsSpan(3));
        }
        
        if (texto == "ID")
        {
            return "ID.";
        }

        return texto;
    }

    /// <summary>
    /// Extrae el contenedor y nombre del blob desde una URL de Azure Blob Storage.
    /// Usa el mismo método que ServicioImagenes en ventas-api para mantener consistencia.
    /// Soporta URLs con formato:
    /// - https://{account}.blob.core.windows.net/{container}/{blob-name}
    /// - https://{account}.blob.core.windows.net/{container}/{blob-name}?{sas-token}
    /// Ejemplo: https://stblobnexsadev01.blob.core.windows.net/imagenes/ImagenesCertificados/1_1_1.png
    ///   segments[0] = "/"
    ///   segments[1] = "imagenes/"
    ///   segments[2+] = "ImagenesCertificados/1_1_1.png"
    /// </summary>
    /// <param name="url">URL de Azure Blob Storage</param>
    /// <returns>Tupla con (contenedor, nombreBlob). Los valores serán null si no se puede parsear.</returns>
    private static (string? contenedor, string? nombreBlob) ExtraerContenedorYNombreBlob(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return (null, null);

        try
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                return (null, null);
            }

            // Verificar que sea una URL de Azure Blob Storage
            if (!uri.Host.Contains(".blob.core.windows.net", StringComparison.OrdinalIgnoreCase))
            {
                return (null, null);
            }

            var segments = uri.Segments;
            
            if (segments.Length < 3)
            {
                return (null, null);
            }

            // Extraer contenedor y nombre del blob de la URL (mismo método que ServicioImagenes en ventas-api)
            // segments[0] = "/"
            // segments[1] = "{container}/"
            // segments[2+] = "{blob-path}"
            var containerName = segments[1].TrimEnd('/');
            var blobName = string.Join("", segments.Skip(2)).TrimStart('/');
            
            // Decodificar el nombre del blob por si tiene caracteres codificados en la URL
            blobName = Uri.UnescapeDataString(blobName);

            return (containerName, blobName);
        }
        catch (UriFormatException)
        {
            return (null, null);
        }
    }
}

