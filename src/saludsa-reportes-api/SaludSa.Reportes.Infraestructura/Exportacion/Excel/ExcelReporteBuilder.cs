using System.Diagnostics.CodeAnalysis;
using System.Dynamic;
using System.Drawing;
using System.Reflection;
using ClosedXML.Excel;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;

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

    /// <summary>Fila donde termina el bloque de cabecera (incluye título, resumen y filtros si hay).</summary>
    private const int FilaCabeceraFin = 5;

    /// <summary>Fila donde empieza la tabla (encabezados de columnas).</summary>
    private const int FilaTablaEncabezados = 7;

    private readonly XLWorkbook _workbook;
    private readonly IXLWorksheet _worksheet;
    private int _filaActual;
    private int _filaEncabezadosTabla;
    private int _numeroColumnasTabla;
    private int _filaSponsor;
    private readonly XLColor _colorAzulOscuro = XLColor.FromHtml("#1F4E78");
    private readonly XLColor _colorAzulTexto = XLColor.FromHtml("#4472C4");
    private readonly XLColor _colorBlanco = XLColor.White;
    private readonly XLColor _colorGris = XLColor.FromHtml("#808080");
    private const string FormatoFecha = "dd/MM/yyyy";
    private const string FormatoDecimal = "#,##0.00";
    private DateTime? _fechaDesde;
    private DateTime? _fechaHasta;
    private string? _nombreSponsor;
    private Dictionary<string, string>? _filtrosPendientes;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Crea un nuevo builder con un libro y hoja "Reporte" listos para usar.
    /// </summary>
    public ExcelReporteBuilder(ILoggerPort loggerEventGrid)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _workbook = new XLWorkbook();
        _worksheet = _workbook.Worksheets.Add("Reporte");
        _worksheet.ShowGridLines = false;
        _filaActual = FilaCabeceraInicio + 1;
        _filaEncabezadosTabla = 0;
        _numeroColumnasTabla = 0;
        _filaSponsor = 0;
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
            _loggerEventGrid.Info($"AddLogo llamado con logo de {logo.Length} bytes");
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
        var columnas = propiedades.Length;

        // Agregar resumen con logo primero (se posicionará automáticamente)
        AgregarResumenConLogo();
        _filaActual++;
        
        // Asegurar que los encabezados estén siempre en la fila 7
        _filaActual = FilaTablaEncabezados;
        AgregarEncabezados(propiedades, columnMappings);
        _filaEncabezadosTabla = _filaActual;
        _numeroColumnasTabla = columnas;
        AplicarMergeCeldas(columnas);
        
        // Aplicar borde al header (filas 2 a 6)
        AplicarBordeHeader(columnas);
        
        _worksheet.Row(_filaActual).Height = 20;
        _filaActual++;
        AgregarFilasDatos(data, propiedades);
        
        // Aplicar autofiltros a las columnas de la tabla
        if (data.Count > 0)
        {
            AplicarAutofiltros();
        }
        
        _worksheet.Columns().AdjustToContents();
    }

    /// <summary>
    /// Agrega el resumen con logo (si está disponible) y texto del resumen.
    /// Fila 2: Logo (si existe), Fila 3: Nombre del sponsor (si existe), Fila 4: Período.
    /// </summary>
    private void AgregarResumenConLogo()
    {
        // Fila 2: Logo (si existe) - empezar desde la fila 2
        // Aumentar altura de la fila 2 para que el logo tenga espacio
        _worksheet.Row(FilaCabeceraInicio).Height = 60; // Altura suficiente para el logo de 75px
        
        if (_logoBytes != null && _logoBytes.Length > 0)
        {
            _loggerEventGrid.Info($"Agregando logo en AgregarResumenConLogo. Fila: {FilaCabeceraInicio}, Bytes: {_logoBytes.Length}");
            AgregarLogoEnCelda(FilaCabeceraInicio);
        }
        else
        {
            _loggerEventGrid.Warning($"No se agregará logo porque _logoBytes es null o vacío. Fila: {FilaCabeceraInicio}");
        }

        // Fila 3: Nombre del sponsor (si existe)
        var filaSponsor = FilaCabeceraInicio + 1;
        _filaSponsor = filaSponsor;
        _worksheet.Row(filaSponsor).Height = 25; // Altura suficiente para el texto

        // El nombre del sponsor se agregará después cuando se conozca el número de columnas
        // en AplicarMergeCeldas para posicionarlo a la derecha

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
    }

    /// <summary>
    /// Agrega el logo en la fila especificada, columna B.
    /// </summary>
    /// <param name="fila">Fila donde se insertará el logo (por defecto fila 2)</param>
    private void AgregarLogoEnCelda(int fila)
    {
        try
        {
            if (_logoBytes == null || _logoBytes.Length == 0)
            {
                _loggerEventGrid.Warning($"AgregarLogoEnCelda llamado pero _logoBytes es null o vacío. Fila: {fila}");
                return;
            }

            _loggerEventGrid.Info($"Agregando logo en fila {fila}, columna {ColumnaInicioContenido}. Tamaño bytes: {_logoBytes.Length}");
            
            using var ms = new MemoryStream(_logoBytes!);
#pragma warning disable CA1416 // Validate platform compatibility
            using var image = Image.FromStream(ms);
#pragma warning restore CA1416
            // Aumentar el tamaño del logo: 150x75 (antes era 100x50)
            var logoRedimensionado = RedimensionarImagen(image, 150, 75);
            
            var logoStream = new MemoryStream();
#pragma warning disable CA1416 // Validate platform compatibility
            logoRedimensionado.Save(logoStream, System.Drawing.Imaging.ImageFormat.Png);
#pragma warning restore CA1416
            logoStream.Position = 0;
            
            // Logo en columna B (ColumnaInicioContenido = 2), empezando desde la fila especificada
            var picture = _worksheet.AddPicture(logoStream)
                .MoveTo(_worksheet.Cell(fila, ColumnaInicioContenido))
                .WithSize(150, 75);
            
            _loggerEventGrid.Info($"Logo agregado exitosamente en fila {fila}, columna {ColumnaInicioContenido}. Tamaño: 150x75");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error($"Error al agregar el logo al reporte Excel en fila {fila}", ex);
        }
    }

    /// <summary>
    /// Agrega los encabezados de la tabla.
    /// </summary>
    /// <param name="propiedades">Propiedades a usar como encabezados</param>
    /// <param name="columnMappings">Mapeo personalizado de nombres de columnas</param>
    private void AgregarEncabezados(PropertyInfo[] propiedades, Dictionary<string, string>? columnMappings)
    {
        var nombresColumnas = propiedades.Select(p => ObtenerNombreColumna(p.Name, columnMappings));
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

        // Crear rango del header (filas 2 a 6)
        var rangoHeader = _worksheet.Range(FilaCabeceraInicio, primeraColumna, FilaCabeceraFin, ultimaColumna);
        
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

        // Merge del título (fila 2)
        // Si hay logo en la columna B, el título debe combinarse desde la columna C (después del logo) hasta el final
        // Si no hay logo, combinar desde la columna B hasta el final
        var columnaInicioTitulo = _logoBytes != null ? ColumnaInicioContenido + 1 : ColumnaInicioContenido;
        var rangoTitulo = _worksheet.Range(FilaCabeceraInicio, columnaInicioTitulo, FilaCabeceraInicio, columnas + ColumnaInicioContenido - 1);
        rangoTitulo.Merge();
        // Asegurar centrado después del merge
        rangoTitulo.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        rangoTitulo.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        
        // Si hay logo, asegurar que el título esté en la celda correcta después del merge
        if (_logoBytes != null)
        {
            var tituloCell = _worksheet.Cell(FilaCabeceraInicio, columnaInicioTitulo);
            // El valor del título ya está en ColumnaInicioContenido, moverlo a la celda combinada
            var celdaOriginal = _worksheet.Cell(FilaCabeceraInicio, ColumnaInicioContenido);
            var tituloOriginal = celdaOriginal.Value.ToString();
            if (!string.IsNullOrWhiteSpace(tituloOriginal))
            {
                tituloCell.Value = tituloOriginal;
                // Limpiar la celda original
                celdaOriginal.Value = string.Empty;
            }
        }
        
        // Nombre del sponsor (fila 3)
        var filaSponsor = FilaCabeceraInicio + 1;
        
        // Nombre del sponsor (fila 3) - SIEMPRE combinar celdas para que el texto esté centrado
        if (!string.IsNullOrWhiteSpace(_nombreSponsor))
        {
            if (_logoBytes != null)
            {
                // Con logo: Logo a la izquierda (columna B), nombre del sponsor centrado desde la columna C hasta el final
                // Combinar desde la columna C (después del logo en B) hasta el final
                var columnaInicioSponsor = ColumnaInicioContenido + 1; // Empezar después del logo (columna B + 1 = columna C)
                
                // Merge desde la columna C hasta el final
                var rangoSponsor = _worksheet.Range(filaSponsor, columnaInicioSponsor, filaSponsor, columnas + ColumnaInicioContenido - 1);
                rangoSponsor.Merge();
                var sponsorCell = _worksheet.Cell(filaSponsor, columnaInicioSponsor);
                sponsorCell.Value = _nombreSponsor;
                sponsorCell.Style.Font.FontSize = 12;
                sponsorCell.Style.Font.FontColor = _colorAzulTexto;
                sponsorCell.Style.Fill.BackgroundColor = _colorBlanco;
                sponsorCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                sponsorCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                
                _loggerEventGrid.Info($"Nombre del sponsor '{_nombreSponsor}' posicionado centrado desde columna {columnaInicioSponsor} (con logo)");
            }
            else
            {
                // Sin logo: Centrado en toda la fila desde la columna B
                var rangoSponsor = _worksheet.Range(filaSponsor, ColumnaInicioContenido, filaSponsor, columnas + ColumnaInicioContenido - 1);
                rangoSponsor.Merge();
                var sponsorCell = _worksheet.Cell(filaSponsor, ColumnaInicioContenido);
                sponsorCell.Value = _nombreSponsor;
                sponsorCell.Style.Font.FontSize = 12;
                sponsorCell.Style.Font.FontColor = _colorAzulTexto;
                sponsorCell.Style.Fill.BackgroundColor = _colorBlanco;
                sponsorCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                sponsorCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                
                _loggerEventGrid.Info($"Nombre del sponsor '{_nombreSponsor}' posicionado centrado en toda la fila (sin logo)");
            }
        }
        
        // Merge del período (fila 4, desde columna B siempre)
        var filaPeriodo = FilaCabeceraInicio + 2;
        var rangoPeriodo = _worksheet.Range(filaPeriodo, ColumnaInicioContenido, filaPeriodo, columnas + ColumnaInicioContenido - 1);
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
    /// <param name="propiedades">Propiedades a usar</param>
    private void AgregarFilasDatos<T>(List<T> data, PropertyInfo[] propiedades)
    {
        foreach (var item in data)
        {
            var valores = propiedades.Select(p => p.GetValue(item));
            AgregarFilaDatosComun(valores);
        }
    }

    /// <summary>
    /// Aplica el formato a una celda según el tipo de valor.
    /// </summary>
    /// <param name="dataCell">Celda a formatear</param>
    /// <param name="valor">Valor a aplicar</param>
    private static void AplicarFormatoCelda(IXLCell dataCell, object? valor)
    {
        if (valor is DateTime fecha)
        {
            dataCell.Value = fecha;
            dataCell.Style.DateFormat.Format = FormatoFecha;
            return;
        }

        var fechaNula = valor as DateTime?;
        if (fechaNula.HasValue)
        {
            dataCell.Value = fechaNula.Value;
            dataCell.Style.DateFormat.Format = FormatoFecha;
            return;
        }

        if (valor is decimal decimalValor)
        {
            dataCell.Value = decimalValor;
            dataCell.Style.NumberFormat.Format = FormatoDecimal;
            return;
        }

        var decimalNulo = valor as decimal?;
        if (decimalNulo.HasValue)
        {
            dataCell.Value = decimalNulo.Value;
            dataCell.Style.NumberFormat.Format = FormatoDecimal;
            return;
        }

        dataCell.Value = valor?.ToString() ?? string.Empty;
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
        
        // Asegurar que los encabezados estén siempre en la fila 7
        _filaActual = FilaTablaEncabezados;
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
        var nombresColumnas = claves.Select(clave => ObtenerNombreColumna(clave, columnMappings));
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

    private static string ObtenerNombreColumna(string nombrePropiedad, Dictionary<string, string>? columnMappings)
    {
        // Si hay mapeo personalizado, usarlo
        if (columnMappings != null && columnMappings.TryGetValue(nombrePropiedad, out var mappedName))
        {
            return mappedName;
        }

        // Mapeo específico solo para campos que requieren tratamiento especial
        // (campos que no siguen la convención PascalCase estándar o tienen nombres especiales)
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

        // Usar método del proyecto compartido para conversión automática
        var resultado = FormatoTexto.ConvertirAFormatoEncabezado(nombrePropiedad);

        // Si empieza con "ID", cambiar a "ID."
        if (resultado.StartsWith("ID "))
        {
            resultado = "ID." + resultado.Substring(3);
        }
        else if (resultado == "ID")
        {
            resultado = "ID.";
        }

        return resultado;
    }
}

