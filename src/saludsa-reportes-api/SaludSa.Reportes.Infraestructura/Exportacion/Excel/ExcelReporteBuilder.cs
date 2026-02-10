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

    /// <summary>Fila donde termina el bloque de cabecera; el borde va por la parte baja de la fila 5.</summary>
    private const int FilaCabeceraFin = 5;

    /// <summary>Fila donde empieza la tabla (encabezados de columnas).</summary>
    private const int FilaTablaEncabezados = 7;

    private readonly XLWorkbook _workbook;
    private readonly IXLWorksheet _worksheet;
    private int _filaActual;
    private readonly XLColor _colorAzulOscuro = XLColor.FromHtml("#1F4E78");
    private readonly XLColor _colorAzulTexto = XLColor.FromHtml("#4472C4");
    private readonly XLColor _colorBlanco = XLColor.White;
    private readonly XLColor _colorGris = XLColor.FromHtml("#808080");
    private const string FormatoFecha = "dd/MM/yyyy";
    private const string FormatoDecimal = "#,##0.00";
    private DateTime? _fechaDesde;
    private DateTime? _fechaHasta;
    private string? _nombreSponsor;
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
    }

    /// <summary>
    /// Agrega el encabezado del reporte con título y rango de fechas (opcional).
    /// </summary>
    public void AddHeader(string titulo, DateTime? fechaDesde = null, DateTime? fechaHasta = null)
    {
        _fechaDesde = fechaDesde;
        _fechaHasta = fechaHasta;

        // Fila 2: Título en B. El merge de B a penúltima columna y el centrado se aplican después
        // en AplicarMergeYBordeCabecera cuando se conoce el número de columnas de la tabla.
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
        if (logo == null) return;

        try
        {
            using var ms = new MemoryStream(logo);
#pragma warning disable CA1416 // Validate platform compatibility
            using var image = Image.FromStream(ms);
#pragma warning restore CA1416

            // Redimensionar a 100x50px manteniendo proporción
            var logoRedimensionado = RedimensionarImagen(image, 100, 50);

            // Agregar logo en Fila 3, Columna A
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

        // Fila 2: Vacía
        _filaActual++;

        var propiedades = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var columnas = propiedades.Length;

        AgregarResumenConLogo();
        _filaActual++;
        AgregarEncabezados(propiedades, columnMappings);
        AplicarMergeCeldas(columnas);
        _worksheet.Row(_filaActual).Height = 20;
        _filaActual++;
        AgregarFilasDatos(data, propiedades);
        _worksheet.Columns().AdjustToContents();
    }

    /// <summary>
    /// Agrega la fila de resumen con el logo si está disponible.
    /// </summary>
    private void AgregarResumenConLogo()
    {
        var resumenTexto = GenerarResumenFechas();
        var resumenCell = _worksheet.Cell(_filaActual, 1);
        
        if (_logoBytes != null)
        {
            resumenCell = AgregarLogoEnCelda();
        }

        // Si hay nombre de sponsor, agregarlo al resumen
        if (!string.IsNullOrWhiteSpace(_nombreSponsor))
        {
            resumenTexto = $"{_nombreSponsor} | {resumenTexto}";
        }

        resumenCell.Value = resumenTexto;
        resumenCell.Style.Font.FontSize = 12;
        resumenCell.Style.Font.FontColor = _colorBlanco;
        resumenCell.Style.Fill.BackgroundColor = _colorAzulOscuro;
        resumenCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        resumenCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        _worksheet.Row(_filaActual).Height = 25;
    }

    /// <summary>
    /// Agrega el logo en la celda actual y retorna la celda para el texto del resumen.
    /// </summary>
    /// <returns>Celda para el texto del resumen (columna 2 si hay logo, columna 1 si no)</returns>
    private IXLCell AgregarLogoEnCelda()
    {
        try
        {
            using var ms = new MemoryStream(_logoBytes!);
#pragma warning disable CA1416 // Validate platform compatibility
            using var image = Image.FromStream(ms);
#pragma warning restore CA1416
            var logoRedimensionado = RedimensionarImagen(image, 100, 50);
            
            var logoStream = new MemoryStream();
#pragma warning disable CA1416 // Validate platform compatibility
            logoRedimensionado.Save(logoStream, System.Drawing.Imaging.ImageFormat.Png);
#pragma warning restore CA1416
            logoStream.Position = 0;
            
            _worksheet.AddPicture(logoStream)
                .MoveTo(_worksheet.Cell(_filaActual, 1))
                .WithSize(100, 50);
            
            return _worksheet.Cell(_filaActual, 2);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al agregar el logo al reporte Excel", ex);
            return _worksheet.Cell(_filaActual, 1);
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
    /// Aplica el merge de celdas para el título y el resumen.
    /// </summary>
    /// <param name="columnas">Número de columnas</param>
    private void AplicarMergeCeldas(int columnas)
    {
        if (columnas <= 0)
        {
            return;
        }

        _worksheet.Range(1, 1, 1, columnas).Merge();
        
        var filaResumen = _filaActual - 1;
        var columnaInicioResumen = _logoBytes != null ? 2 : 1;
        _worksheet.Range(filaResumen, columnaInicioResumen, filaResumen, columnas).Merge();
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

        // Fila 2: Vacía
        _filaActual++;

#pragma warning disable CS8619 // Nullability of reference types in value doesn't match target type
        var primerObjeto = (IDictionary<string, object>)data[0];
#pragma warning restore CS8619
        var todasLasClaves = primerObjeto.Keys.ToList();
        var columnas = todasLasClaves.Count;

        AgregarResumenConLogo();
        _filaActual++;
        AgregarEncabezadosDinamicos(todasLasClaves, columnMappings);
        AplicarMergeCeldas(columnas);
        _worksheet.Row(_filaActual).Height = 20;
        _filaActual++;
        AgregarFilasDatosDinamicos(data, todasLasClaves);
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
        var columnaActual = 1;

        foreach (var nombreColumna in nombresColumnas)
        {
            var headerCell = _worksheet.Cell(_filaActual, columnaActual);
            headerCell.Value = nombreColumna;
            headerCell.Style.Font.Bold = true;
            headerCell.Style.Font.FontColor = _colorBlanco;
            headerCell.Style.Fill.BackgroundColor = _colorAzulTexto;
            headerCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            headerCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            headerCell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            headerCell.Style.Border.OutsideBorderColor = XLColor.Black;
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
        var columnaActual = 1;
        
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

