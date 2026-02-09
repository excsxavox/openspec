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
public class ExcelReporteBuilder : IReporteBuilder
{
    private readonly XLWorkbook _workbook;
    private readonly IXLWorksheet _worksheet;
    private int _filaActual;
    private readonly XLColor _colorAzulOscuro = XLColor.FromHtml("#1F4E78");
    private readonly XLColor _colorBlanco = XLColor.White;
    private readonly XLColor _colorGris = XLColor.FromHtml("#808080");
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
            using var image = Image.FromStream(ms);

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
    private Image RedimensionarImagen(Image imagenOriginal, int anchoMaximo, int altoMaximo)
    {
        var ratioX = (double)anchoMaximo / imagenOriginal.Width;
        var ratioY = (double)altoMaximo / imagenOriginal.Height;
        var ratio = Math.Min(ratioX, ratioY);

        var nuevoAncho = (int)(imagenOriginal.Width * ratio);
        var nuevoAlto = (int)(imagenOriginal.Height * ratio);

        var nuevaImagen = new Bitmap(nuevoAncho, nuevoAlto);
        using (var graphics = Graphics.FromImage(nuevaImagen))
        {
            graphics.DrawImage(imagenOriginal, 0, 0, nuevoAncho, nuevoAlto);
        }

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

        // Fila 3: Resumen de fechas
        var resumenTexto = GenerarResumenFechas();
        var resumenCell = _worksheet.Cell(_filaActual, 1);
        
        if (_logoBytes != null)
        {
            // Si hay logo, colocarlo en A3 y el texto desde B3
            try
            {
                using var ms = new MemoryStream(_logoBytes);
                using var image = Image.FromStream(ms);
                var logoRedimensionado = RedimensionarImagen(image, 100, 50);
                
                // Convertir Image a MemoryStream para ClosedXML
                var logoStream = new MemoryStream();
                logoRedimensionado.Save(logoStream, System.Drawing.Imaging.ImageFormat.Png);
                logoStream.Position = 0;
                
                // ClosedXML tomará posesión del stream, no usar using aquí
                _worksheet.AddPicture(logoStream)
                    .MoveTo(_worksheet.Cell(_filaActual, 1))
                    .WithSize(100, 50);
                
                resumenCell = _worksheet.Cell(_filaActual, 2);
            }
            catch (Exception ex)
            {
                // Si falla, continuar sin logo
                _loggerEventGrid.Error("Error al agregar el logo al reporte Excel", ex);
            }
        }

        resumenCell.Value = resumenTexto;
        resumenCell.Style.Font.FontSize = 12;
        resumenCell.Style.Font.FontColor = _colorBlanco;
        resumenCell.Style.Fill.BackgroundColor = _colorAzulOscuro;
        resumenCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        resumenCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        _worksheet.Row(_filaActual).Height = 25;

        // Fila 4: Vacía
        _filaActual++;

        // Fila 5: Encabezados
        var propiedades = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var columnas = propiedades.Length;
        var columnaActual = 1;

        foreach (var propiedad in propiedades)
        {
            var nombreColumna = ObtenerNombreColumna(propiedad.Name, columnMappings);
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

        // Merge para título y resumen
        if (columnas > 0)
        {
            _worksheet.Range(1, 1, 1, columnas).Merge();
            if (_logoBytes != null)
            {
                _worksheet.Range(_filaActual - 1, 2, _filaActual - 1, columnas).Merge();
            }
            else
            {
                _worksheet.Range(_filaActual - 1, 1, _filaActual - 1, columnas).Merge();
            }
        }

        _worksheet.Row(_filaActual).Height = 20;
        _filaActual++;

        // Filas de datos
        foreach (var item in data)
        {
            columnaActual = 1;
            foreach (var propiedad in propiedades)
            {
                var dataCell = _worksheet.Cell(_filaActual, columnaActual);
                var valor = propiedad.GetValue(item);

                // Aplicar formato según el tipo
                if (valor is DateTime fecha)
                {
                    dataCell.Value = fecha;
                    dataCell.Style.DateFormat.Format = "dd/MM/yyyy";
                }
                else if (valor != null && valor.GetType() == typeof(DateTime?))
                {
                    var fechaNula = (DateTime?)valor;
                    if (fechaNula.HasValue)
                    {
                        dataCell.Value = fechaNula.Value;
                        dataCell.Style.DateFormat.Format = "dd/MM/yyyy";
                    }
                }
                else if (valor is decimal decimalValor)
                {
                    dataCell.Value = decimalValor;
                    dataCell.Style.NumberFormat.Format = "#,##0.00";
                }
                else if (valor != null && valor.GetType() == typeof(decimal?))
                {
                    var decimalNulo = (decimal?)valor;
                    if (decimalNulo.HasValue)
                    {
                        dataCell.Value = decimalNulo.Value;
                        dataCell.Style.NumberFormat.Format = "#,##0.00";
                    }
                }
                else
                {
                    dataCell.Value = valor?.ToString() ?? string.Empty;
                }

                dataCell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                dataCell.Style.Border.OutsideBorderColor = XLColor.Black;
                columnaActual++;
            }
            _filaActual++;
        }

        // Auto-ajustar todas las columnas
        _worksheet.Columns().AdjustToContents();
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

        // Fila 3: Resumen de fechas
        var resumenTexto = GenerarResumenFechas();
        var resumenCell = _worksheet.Cell(_filaActual, 1);
        
        if (_logoBytes != null)
        {
            try
            {
                using var ms = new MemoryStream(_logoBytes);
                using var image = Image.FromStream(ms);
                var logoRedimensionado = RedimensionarImagen(image, 100, 50);
                
                var logoStream = new MemoryStream();
                logoRedimensionado.Save(logoStream, System.Drawing.Imaging.ImageFormat.Png);
                logoStream.Position = 0;
                
                _worksheet.AddPicture(logoStream)
                    .MoveTo(_worksheet.Cell(_filaActual, 1))
                    .WithSize(100, 50);
                
                resumenCell = _worksheet.Cell(_filaActual, 2);
            }
            catch (Exception ex)
            {
                // Si falla, continuar sin logo
                _loggerEventGrid.Error("Error al agregar el logo al reporte Excel (tabla dinámica)", ex);
            }
        }

        resumenCell.Value = resumenTexto;
        resumenCell.Style.Font.FontSize = 12;
        resumenCell.Style.Font.FontColor = _colorBlanco;
        resumenCell.Style.Fill.BackgroundColor = _colorAzulOscuro;
        resumenCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        resumenCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        _worksheet.Row(_filaActual).Height = 25;

        // Fila 4: Vacía
        _filaActual++;

        // Fila 5: Encabezados - Extraer todas las claves del primer objeto dinámico
        var primerObjeto = (IDictionary<string, object>)data[0];
        var todasLasClaves = primerObjeto.Keys.ToList();
        var columnas = todasLasClaves.Count;
        var columnaActual = 1;

        foreach (var clave in todasLasClaves)
        {
            var nombreColumna = ObtenerNombreColumna(clave, columnMappings);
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

        // Merge para título y resumen
        if (columnas > 0)
        {
            _worksheet.Range(1, 1, 1, columnas).Merge();
            if (_logoBytes != null)
            {
                _worksheet.Range(_filaActual - 1, 2, _filaActual - 1, columnas).Merge();
            }
            else
            {
                _worksheet.Range(_filaActual - 1, 1, _filaActual - 1, columnas).Merge();
            }
        }

        _worksheet.Row(_filaActual).Height = 20;
        _filaActual++;

        // Filas de datos
        foreach (var item in data)
        {
            columnaActual = 1;
            var diccionario = (IDictionary<string, object>)item;
            
            foreach (var clave in todasLasClaves)
            {
                var dataCell = _worksheet.Cell(_filaActual, columnaActual);
                var valor = diccionario.TryGetValue(clave, out var valorObjeto) ? valorObjeto : null;

                // Aplicar formato según el tipo
                if (valor is DateTime fecha)
                {
                    dataCell.Value = fecha;
                    dataCell.Style.DateFormat.Format = "dd/MM/yyyy";
                }
                else if (valor != null && valor.GetType() == typeof(DateTime?))
                {
                    var fechaNula = (DateTime?)valor;
                    if (fechaNula.HasValue)
                    {
                        dataCell.Value = fechaNula.Value;
                        dataCell.Style.DateFormat.Format = "dd/MM/yyyy";
                    }
                }
                else if (valor is decimal decimalValor)
                {
                    dataCell.Value = decimalValor;
                    dataCell.Style.NumberFormat.Format = "#,##0.00";
                }
                else if (valor != null && valor.GetType() == typeof(decimal?))
                {
                    var decimalNulo = (decimal?)valor;
                    if (decimalNulo.HasValue)
                    {
                        dataCell.Value = decimalNulo.Value;
                        dataCell.Style.NumberFormat.Format = "#,##0.00";
                    }
                }
                else
                {
                    dataCell.Value = valor?.ToString() ?? string.Empty;
                }

                dataCell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                dataCell.Style.Border.OutsideBorderColor = XLColor.Black;
                columnaActual++;
            }
            _filaActual++;
        }

        // Auto-ajustar todas las columnas
        _worksheet.Columns().AdjustToContents();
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

    private string ObtenerNombreColumna(string nombrePropiedad, Dictionary<string, string>? columnMappings)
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

