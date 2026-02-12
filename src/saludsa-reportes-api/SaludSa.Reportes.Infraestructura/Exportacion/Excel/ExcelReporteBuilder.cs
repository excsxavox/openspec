using System.Diagnostics.CodeAnalysis;
using System.Dynamic;
using System.Drawing;
using System.Reflection;
using ClosedXML.Excel;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;

namespace Reportes.Infraestructura.Exportacion.Excel;

/// <summary>
/// Builder para construir reportes en formato Excel usando ClosedXML
/// </summary>
[SuppressMessage("Interoperability", "CA1416:Validate platform compatibility", Justification = "Esta clase utiliza APIs de System.Drawing (Image.FromStream, Image.Save, Bitmap, Graphics, ImageFormat) que son específicas de Windows. La aplicación está diseñada para ejecutarse en Windows.")]
public class ExcelReporteBuilder : IReporteBuilder
{
    private readonly XLWorkbook _workbook;
    private readonly IXLWorksheet _worksheet;
    private int _filaActual;
    private readonly XLColor _colorAzulOscuro = XLColor.FromHtml("#1F4E78");
    private readonly XLColor _colorBlanco = XLColor.White;
    private readonly XLColor _colorGris = XLColor.FromHtml("#808080");
    private const string FormatoFecha = "dd/MM/yyyy";
    private const string FormatoDecimal = "#,##0.00";
    private DateTime? _fechaDesde;
    private DateTime? _fechaHasta;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Crea un nuevo builder con un libro y hoja "Reporte" listos para usar.
    /// </summary>
    public ExcelReporteBuilder(ILoggerPort loggerEventGrid)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _workbook = new XLWorkbook();
        _worksheet = _workbook.Worksheets.Add("Reporte");
        _filaActual = 1;
    }

    /// <summary>
    /// Agrega el encabezado del reporte con título y rango de fechas (opcional).
    /// </summary>
    public void AddHeader(string titulo, DateTime? fechaDesde = null, DateTime? fechaHasta = null)
    {
        _fechaDesde = fechaDesde;
        _fechaHasta = fechaHasta;

        // Fila 1: Título
        var tituloCell = _worksheet.Cell(_filaActual, 1);
        tituloCell.Value = titulo;
        tituloCell.Style.Font.FontSize = 16;
        tituloCell.Style.Font.Bold = true;
        tituloCell.Style.Font.FontColor = _colorBlanco;
        tituloCell.Style.Fill.BackgroundColor = _colorAzulOscuro;
        tituloCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        tituloCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        _worksheet.Row(_filaActual).Height = 30;

        // Merge para el título (se ajustará cuando sepamos el número de columnas)
        _filaActual++;
    }

    /// <summary>
    /// Agrega el logo del reporte (opcional); se redimensiona y se usa al construir el documento.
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
        
        // Filtrar y ordenar propiedades según atributos ExcelColumnAttribute
        var propiedadesOrdenadas = OrdenarYFiltrarPropiedades(propiedades);
        var columnas = propiedadesOrdenadas.Count;

        AgregarResumenConLogo();
        _filaActual++;
        AgregarEncabezados(propiedadesOrdenadas, columnMappings);
        AplicarMergeCeldas(columnas);
        _worksheet.Row(_filaActual).Height = 20;
        _filaActual++;
        AgregarFilasDatos(data, propiedadesOrdenadas);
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
        var nombresColumnas = claves.Select(clave => ObtenerNombreColumnaDesdeString(clave, columnMappings));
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
            headerCell.Style.Fill.BackgroundColor = _colorAzulOscuro;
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

        // Agregar mensaje en la siguiente fila
        var mensajeCell = _worksheet.Cell(_filaActual, 1);
        mensajeCell.Value = mensaje;
        mensajeCell.Style.Font.FontColor = _colorGris;
        mensajeCell.Style.Font.Italic = true;
        mensajeCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        mensajeCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        
        // Merge para el mensaje
        if (columnasTotales > 0)
        {
            _worksheet.Range(_filaActual, 1, _filaActual, columnasTotales).Merge();
        }
        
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
            return $"Ventas Realizadas del {_fechaDesde.Value:dd/MM/yyyy} al {_fechaHasta.Value:dd/MM/yyyy}";
        }
        else if (_fechaDesde.HasValue)
        {
            return $"Ventas Realizadas desde el {_fechaDesde.Value:dd/MM/yyyy}";
        }
        else if (_fechaHasta.HasValue)
        {
            return $"Ventas Realizadas hasta el {_fechaHasta.Value:dd/MM/yyyy}";
        }
        return "Ventas Realizadas";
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

        // 2. SEGUNDA PRIORIDAD: Casos especiales hardcodeados (solo para columnas dinámicas o casos que no pueden generarse automáticamente)
        var mapeoEspecifico = nombrePropiedad switch
        {
            // Casos especiales que no pueden generarse automáticamente
            "NumeroCertificado" => "NUM. CERTIFICADO", // Requiere punto después de NUM (solo si no tiene atributo ExcelColumn)
            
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
}

