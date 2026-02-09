using System.Drawing;
using System.Reflection;
using System.Runtime.Versioning;
using ClosedXML.Excel;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Utilities;

namespace Reportes.Infraestructura.Exportacion.Excel;

/// <summary>
/// Builder para construir reportes en formato Excel usando ClosedXML.
/// Usa System.Drawing para redimensionar el logo; compatible con Windows.
/// </summary>
[SupportedOSPlatform("windows")]
public class ExcelReporteBuilder : IReporteBuilder
{
    /// <summary>Columna desde la que empieza todo el contenido del reporte (B).</summary>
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
    private readonly XLColor _colorBordeCabecera = XLColor.FromHtml("#D9D9D9");
    private DateTime? _fechaDesde;
    private DateTime? _fechaHasta;

    /// <summary>
    /// Crea un nuevo builder con un libro y hoja "Reporte" listos para usar.
    /// </summary>
    public ExcelReporteBuilder()
    {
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

        // Fila 2: Título (cabecera desde columna B; estilo fondo blanco, texto azul)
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
        catch (Exception)
        {
            // Si hay error al procesar el logo, continuar sin él
            _logoBytes = null;
        }
    }

    private byte[]? _logoBytes;
    private string? _nombreSponsor;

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

    /// <inheritdoc />
    public void AddSponsorNombre(string? nombreSponsor)
    {
        _nombreSponsor = nombreSponsor;
    }

    private const int FilaSponsor = 3;
    private const int FilaPeriodo = 4;

    /// <summary>
    /// Agrega la tabla con los datos del reporte; las columnas se obtienen por reflexión o por columnMappings.
    /// </summary>
    public void AddTable<T>(List<T> data, Dictionary<string, string>? columnMappings = null)
    {
        data ??= new List<T>();

        var propiedades = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var columnas = propiedades.Length;
        var ultimaColumnaDatos = ColumnaInicioContenido + columnas - 1;

        EscribirFilaSponsorYPeriodo(ultimaColumnaDatos);
        AplicarMergeYBordeCabecera(ultimaColumnaDatos, columnas);

        _filaActual = FilaTablaEncabezados;
        EscribirEncabezadosTabla(propiedades, columnMappings);
        _worksheet.Row(_filaActual).Height = 20;
        _filaActual++;

        EscribirFilasDatos(data, propiedades);

        if (columnas > 0 && _filaActual - 1 >= FilaTablaEncabezados)
        {
            _worksheet.Range(FilaTablaEncabezados, ColumnaInicioContenido, _filaActual - 1, ultimaColumnaDatos).SetAutoFilter();
        }

        _worksheet.Columns().AdjustToContents();
    }

    /// <summary>
    /// Escribe fila 3 (sponsor + logo opcional a la derecha del header) y fila 4 (periodo).
    /// </summary>
    /// <param name="ultimaColumnaDatos">Última columna del contenido del reporte; el logo se coloca a la derecha (columna siguiente).</param>
    private void EscribirFilaSponsorYPeriodo(int ultimaColumnaDatos)
    {
        var celdaSponsor = _worksheet.Cell(FilaSponsor, ColumnaInicioContenido);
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
                // Logo a la derecha del header (al lado derecho cuando viene con id sponsor)
                var columnaLogo = ultimaColumnaDatos + 1;
                _worksheet.AddPicture(logoStream)
                    .MoveTo(_worksheet.Cell(FilaSponsor, columnaLogo))
                    .WithSize(100, 50);
                celdaSponsor = _worksheet.Cell(FilaSponsor, ColumnaInicioContenido);
            }
            catch
            {
                // Si falla, continuar sin logo
            }
        }

        if (!string.IsNullOrEmpty(_nombreSponsor))
        {
            celdaSponsor.Value = _nombreSponsor;
            celdaSponsor.Style.Font.FontSize = 12;
            celdaSponsor.Style.Font.Bold = true;
            celdaSponsor.Style.Font.FontColor = _colorAzulTexto;
            celdaSponsor.Style.Fill.BackgroundColor = _colorBlanco;
            celdaSponsor.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            celdaSponsor.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }

        _worksheet.Row(FilaSponsor).Height = 25;

        var celdaPeriodo = _worksheet.Cell(FilaPeriodo, ColumnaInicioContenido);
        celdaPeriodo.Value = GenerarResumenFechas();
        celdaPeriodo.Style.Font.FontSize = 12;
        celdaPeriodo.Style.Font.FontColor = _colorAzulTexto;
        celdaPeriodo.Style.Fill.BackgroundColor = _colorBlanco;
        celdaPeriodo.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        celdaPeriodo.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        _worksheet.Row(FilaPeriodo).Height = 25;
    }

    /// <summary>
    /// Aplica merge y borde al bloque de cabecera (filas 2-5).
    /// Layout: fila 2 = título, fila 3 = sponsor (si existe), fila 4 = periodo/fecha búsqueda, fila 5 = vacía; borde inferior en fila 5.
    /// </summary>
    private void AplicarMergeYBordeCabecera(int ultimaColumnaDatos, int columnas)
    {
        if (columnas <= 0)
        {
            return;
        }

        _worksheet.Range(FilaCabeceraInicio, ColumnaInicioContenido, FilaCabeceraInicio, ultimaColumnaDatos).Merge();
        _worksheet.Range(FilaSponsor, ColumnaInicioContenido, FilaSponsor, ultimaColumnaDatos).Merge();
        _worksheet.Range(FilaPeriodo, ColumnaInicioContenido, FilaPeriodo, ultimaColumnaDatos).Merge();
        _worksheet.Range(FilaCabeceraFin, ColumnaInicioContenido, FilaCabeceraFin, ultimaColumnaDatos).Merge();

        var rangoCabecera = _worksheet.Range(FilaCabeceraInicio, ColumnaInicioContenido, FilaCabeceraFin, ultimaColumnaDatos);
        rangoCabecera.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        rangoCabecera.Style.Border.OutsideBorderColor = _colorBordeCabecera;
        rangoCabecera.Style.Border.InsideBorder = XLBorderStyleValues.None;

        for (var f = FilaCabeceraInicio; f < FilaCabeceraFin; f++)
        {
            _worksheet.Range(f, ColumnaInicioContenido, f, ultimaColumnaDatos).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            _worksheet.Range(f, ColumnaInicioContenido, f, ultimaColumnaDatos).Style.Border.BottomBorderColor = _colorBlanco;
            _worksheet.Range(f + 1, ColumnaInicioContenido, f + 1, ultimaColumnaDatos).Style.Border.TopBorder = XLBorderStyleValues.Thin;
            _worksheet.Range(f + 1, ColumnaInicioContenido, f + 1, ultimaColumnaDatos).Style.Border.TopBorderColor = _colorBlanco;
        }
    }

    /// <summary>
    /// Escribe la fila de encabezados de la tabla (fila 7).
    /// </summary>
    private void EscribirEncabezadosTabla(PropertyInfo[] propiedades, Dictionary<string, string>? columnMappings)
    {
        var columnaActual = ColumnaInicioContenido;
        foreach (var propiedad in propiedades)
        {
            var headerCell = _worksheet.Cell(_filaActual, columnaActual);
            headerCell.Value = ObtenerNombreColumna(propiedad.Name, columnMappings);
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
    /// Escribe todas las filas de datos aplicando formato por tipo.
    /// </summary>
    private void EscribirFilasDatos<T>(List<T> data, PropertyInfo[] propiedades)
    {
        foreach (var item in data)
        {
            var columnaActual = ColumnaInicioContenido;
            foreach (var propiedad in propiedades)
            {
                var dataCell = _worksheet.Cell(_filaActual, columnaActual);
                EscribirValorConFormato(dataCell, propiedad.GetValue(item));
                dataCell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                dataCell.Style.Border.OutsideBorderColor = XLColor.Black;
                columnaActual++;
            }
            _filaActual++;
        }
    }

    /// <summary>
    /// Escribe un valor en la celda aplicando formato según el tipo (fecha, decimal, texto).
    /// </summary>
    private static void EscribirValorConFormato(IXLCell dataCell, object? valor)
    {
        if (valor is DateTime fecha)
        {
            dataCell.Value = fecha;
            dataCell.Style.DateFormat.Format = "dd/MM/yyyy";
            return;
        }

        if (valor != null && valor.GetType() == typeof(DateTime?))
        {
            var fechaNula = (DateTime?)valor;
            if (fechaNula.HasValue)
            {
                dataCell.Value = fechaNula.Value;
                dataCell.Style.DateFormat.Format = "dd/MM/yyyy";
            }
            return;
        }

        if (valor is decimal decimalValor)
        {
            dataCell.Value = decimalValor;
            dataCell.Style.NumberFormat.Format = "#,##0.00";
            return;
        }

        if (valor != null && valor.GetType() == typeof(decimal?))
        {
            var decimalNulo = (decimal?)valor;
            if (decimalNulo.HasValue)
            {
                dataCell.Value = decimalNulo.Value;
                dataCell.Style.NumberFormat.Format = "#,##0.00";
            }
            return;
        }

        dataCell.Value = valor?.ToString() ?? string.Empty;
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

