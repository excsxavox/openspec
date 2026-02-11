using System.Diagnostics.CodeAnalysis;
using System.Dynamic;
using System.Drawing;
using System.Reflection;
using ClosedXML.Excel;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;
using SaludSa.Compartido.Grpc.Clientes;
using Grpc.Core;

namespace Reportes.Infraestructura.Exportacion.Excel;

/// <summary>
/// Builder para construir reportes en formato Excel usando ClosedXML.
/// El logo se inserta con ClosedXML sin depender de System.Drawing (compatible con más entornos).
/// </summary>
[SuppressMessage("Interoperability", "CA1416:Validate platform compatibility", Justification = "Esta clase utiliza APIs de System.Drawing (Image.FromStream, Image.Save, Bitmap, Graphics, ImageFormat) que son específicas de Windows. La aplicación está diseñada para ejecutarse en Windows.")]
public class ExcelReporteBuilder : IReporteBuilder
{
    /// <summary>Columna desde la que empieza el contenido del reporte (B = primera columna de tabla).</summary>
    private const int ColumnaInicioContenido = 2;

    /// <summary>Fila donde empieza la cabecera (título).</summary>
    private const int FilaCabeceraInicio = 2;

    /// <summary>Fila donde termina el bloque de cabecera (incluye título, logo, sponsor, período y filtros). Se calcula dinámicamente.</summary>
    private int _filaCabeceraFin;

    /// <summary>Fila donde empieza la tabla (encabezados de columnas). Se calcula dinámicamente después de los filtros y un espacio.</summary>
    private int _filaTablaEncabezados;

    private readonly XLWorkbook _workbook;
    private readonly IXLWorksheet _worksheet;
    private int _filaActual;
    private int _filaEncabezadosTabla;
    private int _numeroColumnasTabla;
    private readonly XLColor _colorAzulOscuro = XLColor.FromHtml("#0073cf");
    private readonly XLColor _colorAzulTexto = XLColor.FromHtml("#4472C4");
    private readonly XLColor _colorBlanco = XLColor.White;
    private readonly XLColor _colorGris = XLColor.FromHtml("#808080");
    private const string FormatoFecha = "dd/MM/yyyy";
    private const string FormatoDecimal = "#,##0.00";
    private DateTime? _fechaDesde;
    private DateTime? _fechaHasta;
    private string? _nombreSponsor;
    private Dictionary<string, string>? _filtrosPendientes;
    private string? _filtroGrupoProductos;
    private string? _filtroProductos;
    private string? _filtroPlan;
    private string? _filtroZonificacion;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IBlobStorageGrpcClient _blobStorageGrpcClient;
    private readonly IConfiguration _configuration;

    /// <summary>
    /// Crea un nuevo builder con un libro y hoja "Reporte" listos para usar.
    /// </summary>
    public ExcelReporteBuilder(ILoggerPort loggerEventGrid, IBlobStorageGrpcClient blobStorageGrpcClient, IConfiguration configuration)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _blobStorageGrpcClient = blobStorageGrpcClient ?? throw new ArgumentNullException(nameof(blobStorageGrpcClient));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _workbook = new XLWorkbook();
        _worksheet = _workbook.Worksheets.Add("Reporte");
        _worksheet.ShowGridLines = false;
        _filaActual = FilaCabeceraInicio + 1;
        _filaEncabezadosTabla = 0;
        _numeroColumnasTabla = 0;
        _filaCabeceraFin = 0; // Se calculará dinámicamente
        _filaTablaEncabezados = 0; // Se calculará dinámicamente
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
        var tituloCell = _worksheet.Cell(FilaCabeceraInicio, ColumnaInicioContenido);
        tituloCell.Value = titulo;
        tituloCell.Style.Font.FontSize = 16;
        tituloCell.Style.Font.Bold = true;
        tituloCell.Style.Font.FontColor = _colorAzulTexto;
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
    /// </summary>
    /// <param name="grupoProductos">Valor del filtro de grupo de productos (si es null o vacío, se mostrará "Todos")</param>
    /// <param name="productos">Valor del filtro de productos (si es null o vacío o si grupoProductos es "Todos", se mostrará "Todos")</param>
    /// <param name="plan">Valor del filtro de plan (si es null o vacío o si grupoProductos es "Todos", se mostrará "Todos")</param>
    /// <param name="zonificacion">Valor del filtro de zonificación (si es null o vacío, se mostrará "Todos")</param>
    public void SetFiltrosProductosYZonificacion(string? grupoProductos, string? productos, string? plan, string? zonificacion)
    {
        _filtroGrupoProductos = grupoProductos;
        _filtroProductos = productos;
        _filtroPlan = plan;
        _filtroZonificacion = zonificacion;
    }

    /// <summary>
    /// Agrega el logo del reporte (opcional); se inserta al construir la tabla, dentro del header a la derecha.
    /// Se guardan solo los bytes para no depender de System.Drawing en la inserción (compatible con más entornos).
    /// </summary>
    public void AddLogo(byte[]? logo)
    {
        if (logo == null)
        {
            _loggerEventGrid.Warning("AddLogo llamado con logo null");
            return;
        }

        try
        {
            // Nota: El logo se agregará cuando se construya el resumen de fechas
            // Por ahora solo guardamos la imagen para usarla después
            _logoBytes = logo;
        }
        catch (Exception ex)
        {
            // Si hay error al procesar el logo, continuar sin él
            _loggerEventGrid.Error("Error al procesar el logo del reporte", ex);
            _logoBytes = null;
        }
    }

    private byte[]? _logoBytes;

    /// <summary>
    /// Redimensiona la imagen manteniendo la proporción para que quepa en el ancho y alto máximos.
    /// </summary>
    private static Bitmap RedimensionarImagen(Image imagenOriginal, int anchoMaximo, int altoMaximo)
    {
        var ratioX = (double)anchoMaximo / imagenOriginal.Width;
        var ratioY = (double)altoMaximo / imagenOriginal.Height;
        var ratio = Math.Min(ratioX, ratioY);

        var nuevoAncho = (int)(imagenOriginal.Width * ratio);
        var nuevoAlto = (int)(imagenOriginal.Height * ratio);

#pragma warning disable CA1416 // Validate platform compatibility
        var nuevaImagen = new Bitmap(nuevoAncho, nuevoAlto);
        using (var graphics = Graphics.FromImage(nuevaImagen))
        {
            graphics.DrawImage(imagenOriginal, 0, 0, nuevoAncho, nuevoAlto);
        }
#pragma warning restore CA1416

        return nuevaImagen;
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
        
        _worksheet.Columns().AdjustToContents();
    }

    /// <summary>
    /// Agrega el resumen con logo (si está disponible) y texto del resumen.
    /// Fila 2: Título, Fila 3: Logo izquierdo, Nombre del sponsor (centrado), Logo derecho, Fila 4: Período.
    /// </summary>
    private void AgregarResumenConLogo()
    {
        // Fila 2: Título (ya se agregó en AddHeader)
        _worksheet.Row(FilaCabeceraInicio).Height = 30;
        
        // Fila 3: Logo izquierdo y nombre del sponsor (el logo derecho se agregará en AplicarMergeCeldas)
        var filaLogo = FilaCabeceraInicio + 1;
        // La imagen se sobrepondrá sin necesidad de aumentar la altura de la fila
        _worksheet.Row(filaLogo).Height = 25; // Altura estándar, el logo se sobrepondrá
        
        // Logo izquierdo: siempre se descarga desde URL fija
        AgregarLogoEnCelda(filaLogo);

        // El nombre del sponsor se agregará en AplicarMergeCeldas en la fila 3 (misma fila del logo)

        // Fila 4: Período
        var filaPeriodo = FilaCabeceraInicio + 2;
        _filaActual = filaPeriodo;
        var periodoCell = _worksheet.Cell(filaPeriodo, ColumnaInicioContenido);
        var resumenFechas = GenerarResumenFechas();
        
        periodoCell.Value = resumenFechas;
        periodoCell.Style.Font.FontSize = 12;
        periodoCell.Style.Font.FontColor = _colorAzulTexto;
        periodoCell.Style.Fill.BackgroundColor = _colorBlanco;
        periodoCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        periodoCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        _worksheet.Row(filaPeriodo).Height = 20;
        
        // Fila 5 en adelante: Filtros de productos y zonificación (se expanden dinámicamente)
        int ultimaFilaFiltros = AgregarFiltrosEnFila5();
        
        // Calcular dinámicamente dónde termina el header (incluye filtros)
        _filaCabeceraFin = ultimaFilaFiltros;
        
        // Dejar una fila vacía después de los filtros
        int filaEspacio = ultimaFilaFiltros + 1;
        _worksheet.Row(filaEspacio).Height = 10; // Fila vacía con altura mínima
        
        // La tabla comienza después del espacio (dinámicamente, no fijo en fila 7)
        _filaTablaEncabezados = filaEspacio + 1;
    }

    /// <summary>
    /// Agrega el logo izquierdo en la fila especificada, columna B (izquierda).
    /// Obtiene la imagen desde Azure Blob Storage usando gRPC (digitalizacion-api).
    /// </summary>
    /// <param name="fila">Fila donde se insertará el logo</param>
    private void AgregarLogoEnCelda(int fila)
    {
        // Obtener la URL del logo desde configuración (obligatorio)
        var logoUrlIzquierdo = _configuration["Exportacion:LogoUrlIzquierdo"];
        
        if (string.IsNullOrWhiteSpace(logoUrlIzquierdo))
        {
            _loggerEventGrid.Error("La configuración 'Exportacion:LogoUrlIzquierdo' no está definida. No se puede agregar el logo izquierdo.", null);
            return;
        }
        
        try
        {
            _loggerEventGrid.Info($"Iniciando obtención del logo izquierdo desde URL: {logoUrlIzquierdo}, Fila: {fila}");
            
            // Extraer contenedor y nombre del blob desde la URL
            var (contenedor, nombreBlob) = ExtraerContenedorYNombreBlob(logoUrlIzquierdo);
            
            if (string.IsNullOrWhiteSpace(contenedor) || string.IsNullOrWhiteSpace(nombreBlob))
            {
                _loggerEventGrid.Error($"No se pudo extraer contenedor y nombre del blob desde la URL: {logoUrlIzquierdo}. Contenedor: {contenedor ?? "(null)"}, NombreBlob: {nombreBlob ?? "(null)"}", null);
                return;
            }
            
            _loggerEventGrid.Info($"URL parseada exitosamente. Contenedor: {contenedor}, NombreBlob: {nombreBlob}");
            
            // Obtener la imagen desde Azure Blob Storage usando gRPC
            _loggerEventGrid.Info($"Enviando solicitud gRPC para obtener blob. Contenedor: {contenedor}, NombreBlob: {nombreBlob}");
            
            byte[]? logoBytes = null;
            try
            {
                logoBytes = _blobStorageGrpcClient.ObtenerBlobAsync(
                    contenedor,
                    nombreBlob,
                    nombreConexion: null,
                    CancellationToken.None).GetAwaiter().GetResult();
                
                _loggerEventGrid.Info($"Respuesta gRPC recibida. LogoBytes es null: {logoBytes == null}, Tamaño: {logoBytes?.Length ?? 0} bytes");
            }
            catch (RpcException rpcEx)
            {
                _loggerEventGrid.Error($"Error gRPC al obtener blob. StatusCode: {rpcEx.StatusCode}, Detail: {rpcEx.Status.Detail}, Contenedor: {contenedor}, NombreBlob: {nombreBlob}", rpcEx);
                
                if (rpcEx.StatusCode == StatusCode.NotFound)
                {
                    _loggerEventGrid.Warning($"Blob no encontrado en gRPC. Contenedor: {contenedor}, NombreBlob: {nombreBlob}, LogoUrl: {logoUrlIzquierdo}. Se continuará sin logo izquierdo.");
                }
                return;
            }
            catch (Exception grpcEx)
            {
                _loggerEventGrid.Error($"Error inesperado al llamar gRPC para obtener blob. Tipo: {grpcEx.GetType().Name}, Mensaje: {grpcEx.Message}, Contenedor: {contenedor}, NombreBlob: {nombreBlob}", grpcEx);
                return;
            }

            if (logoBytes == null || logoBytes.Length == 0)
            {
                _loggerEventGrid.Warning($"Logo izquierdo obtenido desde gRPC está vacío. URL: {logoUrlIzquierdo}, Contenedor: {contenedor}, NombreBlob: {nombreBlob}, Tamaño: {logoBytes?.Length ?? 0} bytes");
                return;
            }

            _loggerEventGrid.Info($"Logo obtenido correctamente desde gRPC. Tamaño: {logoBytes.Length} bytes");
            
            using var ms = new MemoryStream(logoBytes);
            _loggerEventGrid.Info($"MemoryStream creado. Longitud: {ms.Length} bytes, Posición: {ms.Position}");
            
#pragma warning disable CA1416 // Validate platform compatibility
            using var image = Image.FromStream(ms);
#pragma warning restore CA1416
            _loggerEventGrid.Info($"Image creada exitosamente desde PNG. Dimensiones: {image.Width}x{image.Height}, Formato: {image.RawFormat}, PixelFormat: {image.PixelFormat}");
            
            // Aumentar el tamaño del logo: 150x75 (antes era 100x50)
            _loggerEventGrid.Info($"Redimensionando imagen a 150x75 desde dimensiones originales {image.Width}x{image.Height}");
            var logoRedimensionado = RedimensionarImagen(image, 150, 75);
            _loggerEventGrid.Info($"Imagen redimensionada exitosamente. Dimensiones: {logoRedimensionado.Width}x{logoRedimensionado.Height}, PixelFormat: {logoRedimensionado.PixelFormat}");
            
            var logoStream = new MemoryStream();
            _loggerEventGrid.Info($"Creando nuevo MemoryStream para guardar imagen redimensionada");
#pragma warning disable CA1416 // Validate platform compatibility
            logoRedimensionado.Save(logoStream, System.Drawing.Imaging.ImageFormat.Png);
#pragma warning restore CA1416
            logoStream.Position = 0;
            _loggerEventGrid.Info($"Imagen guardada en MemoryStream como PNG. Tamaño del stream: {logoStream.Length} bytes, Posición: {logoStream.Position}");
            
            // Logo con posición ajustada: en columna B y un poco más abajo
            // Posicionar en la fila original (para que baje) y columna B
            _loggerEventGrid.Info($"Agregando imagen al worksheet. Fila: {fila}, Columna: {ColumnaInicioContenido}, Tamaño: 150x75");
            _loggerEventGrid.Info($"Worksheet nombre: {_worksheet.Name}, Total de imágenes antes: {_worksheet.Pictures.Count}");
            
            var picture = _worksheet.AddPicture(logoStream)
                .MoveTo(_worksheet.Cell(fila, ColumnaInicioContenido))
                .WithSize(150, 75);
            
            _loggerEventGrid.Info($"Imagen agregada al worksheet exitosamente. Total de imágenes después: {_worksheet.Pictures.Count}");
            _loggerEventGrid.Info($"Picture creado. Left inicial: {picture.Left}, Top inicial: {picture.Top}, Width: {picture.Width}, Height: {picture.Height}");
            
            // Ajuste fino adicional con offsets en píxeles para posicionamiento preciso
            // Los valores están en píxeles (1 píxel = 9525 EMU en Excel)
            const int pixelsToEmu = 9525;
            var leftOriginal = picture.Left;
            var topOriginal = picture.Top;
            
            // Mover un poco a la derecha desde la posición base (columna B)
            picture.Left = picture.Left + (3 * pixelsToEmu);
            // Mover un poco hacia abajo desde la posición base (reducido para subir la imagen)
            picture.Top = picture.Top + (3 * pixelsToEmu);
            
            _loggerEventGrid.Info($"Posición de la imagen ajustada. Left original: {leftOriginal}, Left nuevo: {picture.Left}, Top original: {topOriginal}, Top nuevo: {picture.Top}");
            _loggerEventGrid.Info($"Logo izquierdo agregado exitosamente en fila {fila}, columna {ColumnaInicioContenido}");
        }
        catch (System.OutOfMemoryException outOfMemEx)
        {
            _loggerEventGrid.Error($"Error de memoria al procesar el logo izquierdo en fila {fila}. Posible archivo muy grande.", outOfMemEx);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error($"Error inesperado al agregar el logo izquierdo al reporte Excel en fila {fila}. Tipo: {ex.GetType().Name}, Mensaje: {ex.Message}, StackTrace: {ex.StackTrace}", ex);
        }
    }

    /// <summary>
    /// Agrega el logo en la fila especificada, en la columna derecha (última columna).
    /// </summary>
    /// <param name="fila">Fila donde se insertará el logo</param>
    /// <param name="ultimaColumna">Última columna donde se posicionará el logo</param>
    private void AgregarLogoEnCeldaDerecha(int fila, int ultimaColumna)
    {
        try
        {
            if (_logoBytes == null || _logoBytes.Length == 0)
            {
                return;
            }

            using var ms = new MemoryStream(_logoBytes!);
#pragma warning disable CA1416 // Validate platform compatibility
            using var image = Image.FromStream(ms);
#pragma warning restore CA1416
            // Aumentar el tamaño del logo: 150x75
            var logoRedimensionado = RedimensionarImagen(image, 150, 75);
            
            var logoStream = new MemoryStream();
#pragma warning disable CA1416 // Validate platform compatibility
            logoRedimensionado.Save(logoStream, System.Drawing.Imaging.ImageFormat.Png);
#pragma warning restore CA1416
            logoStream.Position = 0;
            
            // Logo en la última columna (derecha), posicionado casi al final
            var picture = _worksheet.AddPicture(logoStream)
                .MoveTo(_worksheet.Cell(fila, ultimaColumna))
                .WithSize(150, 75);
            
            // Ajustar posición para que esté casi al final: mover más a la derecha
            // Los valores están en píxeles (1 píxel = 9525 EMU en Excel)
            const int pixelsToEmu = 9525;
            // Mover el logo más a la derecha para que quede casi al final
            // Usar un offset grande para posicionarlo cerca del borde derecho
            picture.Left = picture.Left + (50 * pixelsToEmu); // Mover 50 píxeles a la derecha para que quede casi al final
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error($"Error al agregar el logo derecho al reporte Excel en fila {fila}, columna {ultimaColumna}", ex);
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
        // Columnas desde ColumnaInicioContenido hasta ColumnaInicioContenido + numeroColumnasTabla - 1
        var primeraColumna = ColumnaInicioContenido;
        var ultimaColumna = ColumnaInicioContenido + _numeroColumnasTabla - 1;
        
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
        var primeraColumna = ColumnaInicioContenido;
        var ultimaColumna = ColumnaInicioContenido + columnas - 1;

        // Crear rango del header (desde fila 2 hasta la última fila de filtros, calculado dinámicamente)
        var rangoHeader = _worksheet.Range(FilaCabeceraInicio, primeraColumna, _filaCabeceraFin, ultimaColumna);
        
        // Aplicar borde exterior al rango completo
        rangoHeader.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        rangoHeader.Style.Border.OutsideBorderColor = XLColor.Black;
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

        // Merge del título (fila 2) - Combinar desde la columna B hasta el final
        var ultimaColumna = columnas + ColumnaInicioContenido - 1;
        var tituloCell = _worksheet.Cell(FilaCabeceraInicio, ColumnaInicioContenido);
        
        // Asegurar que el título tenga valor antes del merge
        var tituloValor = tituloCell.Value.ToString();
        if (string.IsNullOrWhiteSpace(tituloValor))
        {
            // Buscar el título en otras celdas de la fila si no está en B
            for (int col = 1; col <= ultimaColumna; col++)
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
        
        // Hacer el merge desde la columna B
        var rangoTitulo = _worksheet.Range(FilaCabeceraInicio, ColumnaInicioContenido, FilaCabeceraInicio, ultimaColumna);
        rangoTitulo.Merge();
        
        // Establecer el valor del título en la celda combinada
        tituloCell.Value = tituloValor;
        
        // Asegurar centrado después del merge
        rangoTitulo.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        rangoTitulo.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        
        // Fila 3: Logo izquierdo, Nombre del sponsor (centrado), Logo derecho
        var filaLogo = FilaCabeceraInicio + 1;
        
        // Agregar logo derecho en la última columna
        if (_logoBytes != null && _logoBytes.Length > 0)
        {
            AgregarLogoEnCeldaDerecha(filaLogo, ultimaColumna);
        }
        
        // Nombre del sponsor (fila 3) - Combinar desde la columna B hasta el final (entre los logos)
        if (!string.IsNullOrWhiteSpace(_nombreSponsor))
        {
            var rangoSponsor = _worksheet.Range(filaLogo, ColumnaInicioContenido, filaLogo, ultimaColumna);
            rangoSponsor.Merge();
            var sponsorCell = _worksheet.Cell(filaLogo, ColumnaInicioContenido);
            sponsorCell.Value = _nombreSponsor;
            sponsorCell.Style.Font.FontSize = 12;
            sponsorCell.Style.Font.FontColor = _colorAzulTexto;
            sponsorCell.Style.Fill.BackgroundColor = _colorBlanco;
            sponsorCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            sponsorCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }
        
        // Merge del período (fila 4, desde columna B)
        var filaPeriodo = FilaCabeceraInicio + 2;
        var rangoPeriodo = _worksheet.Range(filaPeriodo, ColumnaInicioContenido, filaPeriodo, ultimaColumna);
        rangoPeriodo.Merge();
        // Asegurar centrado después del merge
        rangoPeriodo.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        rangoPeriodo.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
    }

    /// <summary>
    /// Agrega las filas de datos con formato aplicado según el tipo.
    /// </summary>
    /// <typeparam name="T">Tipo de los datos</typeparam>
    /// <param name="data">Lista de datos</param>
    /// <param name="propiedades">Propiedades a usar (ya ordenadas y filtradas)</param>
    private void AgregarFilasDatos<T>(List<T> data, List<PropertyInfo> propiedades)
    {
        foreach (var item in data)
        {
            var valores = propiedades.Select(p => p.GetValue(item));
            AgregarFilaDatosComun(valores);
        }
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
        
        _worksheet.Columns().AdjustToContents();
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
    /// Método común para agregar encabezados de tabla.
    /// </summary>
    /// <param name="nombresColumnas">Nombres de las columnas a agregar</param>
    private void AgregarEncabezadosComun(IEnumerable<string> nombresColumnas)
    {
        var columnaActual = ColumnaInicioContenido;

        foreach (var nombreColumna in nombresColumnas)
        {
            var headerCell = _worksheet.Cell(_filaActual, columnaActual);
            headerCell.Value = nombreColumna;
            headerCell.Style.Font.Bold = true;
            headerCell.Style.Font.FontColor = _colorBlanco;
            headerCell.Style.Fill.BackgroundColor = _colorAzulOscuro;
            headerCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            headerCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            
            // Aplicar bordes completos (todos los lados)
            headerCell.Style.Border.TopBorder = XLBorderStyleValues.Thin;
            headerCell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            headerCell.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
            headerCell.Style.Border.RightBorder = XLBorderStyleValues.Thin;
            headerCell.Style.Border.TopBorderColor = XLColor.Black;
            headerCell.Style.Border.BottomBorderColor = XLColor.Black;
            headerCell.Style.Border.LeftBorderColor = XLColor.Black;
            headerCell.Style.Border.RightBorderColor = XLColor.Black;
            
            columnaActual++;
        }
    }

    /// <summary>
    /// Agrega las filas de datos dinámicos con formato aplicado según el tipo.
    /// </summary>
    /// <param name="data">Lista de datos dinámicos</param>
    /// <param name="todasLasClaves">Lista de todas las claves a procesar</param>
    private void AgregarFilasDatosDinamicos(List<System.Dynamic.ExpandoObject> data, List<string> todasLasClaves)
    {
        foreach (var item in data)
        {
#pragma warning disable CS8619 // Nullability of reference types in value doesn't match target type
            var diccionario = (IDictionary<string, object>)item;
#pragma warning restore CS8619
            
            var valores = todasLasClaves.Select(clave => 
                diccionario.TryGetValue(clave, out var valorObjeto) ? valorObjeto : null);
            AgregarFilaDatosComun(valores);
        }
    }

    /// <summary>
    /// Método común para agregar una fila de datos con formato aplicado.
    /// </summary>
    /// <param name="valores">Valores a agregar en la fila</param>
    private void AgregarFilaDatosComun(IEnumerable<object?> valores)
    {
        var columnaActual = ColumnaInicioContenido;
        
        foreach (var valor in valores)
        {
            var dataCell = _worksheet.Cell(_filaActual, columnaActual);
            AplicarFormatoCelda(dataCell, valor);
            dataCell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            dataCell.Style.Border.OutsideBorderColor = XLColor.Black;
            columnaActual++;
        }
        
        _filaActual++;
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
        var tituloFiltrosCell = _worksheet.Cell(_filaActual, ColumnaInicioContenido);
        tituloFiltrosCell.Value = "Filtros aplicados:";
        tituloFiltrosCell.Style.Font.Bold = true;
        tituloFiltrosCell.Style.Font.FontSize = 11;
        tituloFiltrosCell.Style.Font.FontColor = _colorAzulTexto;
        _worksheet.Row(_filaActual).Height = 18;
        _filaActual++;

        // Agregar cada filtro en una fila
        foreach (var filtro in filtros.OrderBy(f => f.Key))
        {
            var nombreFiltro = FormatearNombreFiltro(filtro.Key);
            var valorFiltro = filtro.Value;

            var nombreCell = _worksheet.Cell(_filaActual, ColumnaInicioContenido);
            nombreCell.Value = $"{nombreFiltro}:";
            nombreCell.Style.Font.Bold = true;
            nombreCell.Style.Font.FontSize = 10;
            nombreCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

            var valorCell = _worksheet.Cell(_filaActual, ColumnaInicioContenido + 1);
            valorCell.Value = valorFiltro;
            valorCell.Style.Font.FontSize = 10;
            valorCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

            _worksheet.Row(_filaActual).Height = 16;
            _filaActual++;
        }

        // Espacio después de los filtros
        _filaActual++;
    }

    /// <summary>
    /// Agrega los filtros de grupo de productos, productos, plan y zonificación en la fila 5 del reporte.
    /// Los filtros se muestran en dos columnas verticales:
    /// - Columna izquierda (B): Grupo de Producto, Producto, Plan (hacia abajo)
    /// - Columna derecha (D): Zonificación (hacia abajo)
    /// Respeta la jerarquía: si grupoProductos es "Todos", no se muestran productos ni plan.
    /// Si no vienen valores en los filtros, muestra "Todos".
    /// </summary>
    /// <returns>La última fila utilizada para los filtros</returns>
    private int AgregarFiltrosEnFila5()
    {
        const int filaInicio = 5;
        const int columnaProductos = ColumnaInicioContenido; // Columna B
        const int columnaZonificacion = ColumnaInicioContenido + 2; // Columna D
        
        int filaActualProductos = filaInicio;
        int filaActualZonificacion = filaInicio;
        
        // Verificar si grupoProductos es "Todos" para aplicar jerarquía
        bool esGrupoProductosTodos = !string.IsNullOrWhiteSpace(_filtroGrupoProductos) && 
                                     _filtroGrupoProductos.Equals("Todos", StringComparison.OrdinalIgnoreCase);
        
        // COLUMNA IZQUIERDA: Filtros de Productos (vertical, hacia abajo)
        // Grupo de Productos (siempre se muestra)
        AgregarFiltroVertical(filaActualProductos++, columnaProductos, "Grupo de Producto:", _filtroGrupoProductos);
        
        // Productos (solo si grupoProductos NO es "Todos")
        if (!esGrupoProductosTodos)
        {
            AgregarFiltroVertical(filaActualProductos++, columnaProductos, "Producto:", _filtroProductos);
            
            // Plan (solo si grupoProductos NO es "Todos")
            AgregarFiltroVertical(filaActualProductos++, columnaProductos, "Plan:", _filtroPlan);
        }
        
        // COLUMNA DERECHA: Filtros de Zonificación (vertical, hacia abajo)
        AgregarFiltroVertical(filaActualZonificacion, columnaZonificacion, "Zonificación:", _filtroZonificacion);
        
        // Ajustar altura de las filas utilizadas
        int ultimaFilaUsada = Math.Max(filaActualProductos - 1, filaActualZonificacion);
        for (int fila = filaInicio; fila <= ultimaFilaUsada; fila++)
        {
            _worksheet.Row(fila).Height = 20;
        }
        
        return ultimaFilaUsada;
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
        // Etiqueta del filtro
        var labelCell = _worksheet.Cell(fila, columna);
        labelCell.Value = etiqueta;
        labelCell.Style.Font.FontSize = 11;
        labelCell.Style.Font.Bold = true;
        labelCell.Style.Font.FontColor = _colorAzulTexto;
        labelCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        
        // Valor del filtro (en la columna siguiente)
        var valueCell = _worksheet.Cell(fila, columna + 1);
        valueCell.Value = string.IsNullOrWhiteSpace(valor) ? "Todos" : valor;
        valueCell.Style.Font.FontSize = 11;
        valueCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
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
        var mensajeCell = _worksheet.Cell(_filaActual, ColumnaInicioContenido);
        mensajeCell.Value = mensaje;
        mensajeCell.Style.Font.FontColor = _colorGris;
        mensajeCell.Style.Font.Italic = true;
        mensajeCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        mensajeCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        
        // Merge para el mensaje (desde columna B)
        var columnaFin = Math.Max(columnasTotales, ColumnaInicioContenido);
        _worksheet.Range(_filaActual, ColumnaInicioContenido, _filaActual, columnaFin).Merge();
        
        _filaActual++;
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

    private string GenerarResumenFechas()
    {
        if (_fechaDesde.HasValue && _fechaHasta.HasValue)
        {
            return $"Periodo: {_fechaDesde.Value:dd/MM/yyyy} al {_fechaHasta.Value:dd/MM/yyyy}";
        }
        if (_fechaDesde.HasValue)
        {
            return $"Periodo: desde {_fechaDesde.Value:dd/MM/yyyy}";
        }
        if (_fechaHasta.HasValue)
        {
            return $"Periodo: hasta {_fechaHasta.Value:dd/MM/yyyy}";
        }
        return "Periodo: —";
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

        // 2. SEGUNDA PRIORIDAD: Casos especiales hardcodeados (mantener compatibilidad con código existente)
        var mapeoEspecifico = nombrePropiedad switch
        {
            // Casos especiales que no pueden generarse automáticamente
            "NumeroCertificado" => "NUM. CERTIFICADO", // Requiere punto después de NUM
            
            // Reporte de Cancelaciones (mantener hasta que se refactorice)
            "CmpNombreGrupoProducto" => "GRUPO PRODUCTO",
            "CmpProducto" => "PRODUCTO",
            "CmpPlanProducto" => "PLAN",
            "DescripcionJson" => "ZONIFICACIÓN",
            "IdJson" => "ZONIFICACIÓN", // Mantener compatibilidad por si acaso
            "FechaRegistro" => "FECHA REGISTRO",
            "MotivoCancelacion" => "MOTIVO CANCELACIÓN",
            "ResponsableCancelacion" => "RESPONSABLE CANCELACIÓN",
            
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

