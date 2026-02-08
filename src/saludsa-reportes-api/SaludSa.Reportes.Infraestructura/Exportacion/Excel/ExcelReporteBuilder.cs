using System.Drawing;
using System.Reflection;
using ClosedXML.Excel;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Utilities;

namespace Reportes.Infraestructura.Exportacion.Excel;

/// <summary>
/// Builder para construir reportes en formato Excel usando ClosedXML
/// </summary>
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

    /// <summary>
    /// Agrega la tabla con los datos del reporte; las columnas se obtienen por reflexión o por columnMappings.
    /// </summary>
    public void AddTable<T>(List<T> data, Dictionary<string, string>? columnMappings = null)
    {
        if (data == null)
        {
            data = new List<T>();
        }

        var propiedades = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var columnas = propiedades.Length;
        var ultimaColumnaDatos = ColumnaInicioContenido + columnas - 1;

        const int FilaSponsor = 3;
        const int FilaPeriodo = 4;

        // Fila 3: Nombre del sponsor (si existe); logo opcional en A
        var celdaSponsorFila = _worksheet.Cell(FilaSponsor, ColumnaInicioContenido);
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
                    .MoveTo(_worksheet.Cell(FilaSponsor, 1))
                    .WithSize(100, 50);

                celdaSponsorFila = _worksheet.Cell(FilaSponsor, ColumnaInicioContenido);
            }
            catch
            {
                // Si falla, continuar sin logo
            }
        }

        if (!string.IsNullOrEmpty(_nombreSponsor))
        {
            celdaSponsorFila.Value = _nombreSponsor;
            celdaSponsorFila.Style.Font.FontSize = 12;
            celdaSponsorFila.Style.Font.Bold = true;
            celdaSponsorFila.Style.Font.FontColor = _colorAzulTexto;
            celdaSponsorFila.Style.Fill.BackgroundColor = _colorBlanco;
            celdaSponsorFila.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            celdaSponsorFila.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }

        _worksheet.Row(FilaSponsor).Height = 25;

        // Fila 4: Fecha de búsqueda / periodo
        var resumenTexto = GenerarResumenFechas();
        var celdaPeriodo = _worksheet.Cell(FilaPeriodo, ColumnaInicioContenido);
        celdaPeriodo.Value = resumenTexto;
        celdaPeriodo.Style.Font.FontSize = 12;
        celdaPeriodo.Style.Font.FontColor = _colorAzulTexto;
        celdaPeriodo.Style.Fill.BackgroundColor = _colorBlanco;
        celdaPeriodo.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        celdaPeriodo.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        _worksheet.Row(FilaPeriodo).Height = 25;

        // Filas 4, 5 y 6: vacías dentro del bloque de cabecera (borde hasta 5-6). Tabla empieza en fila 7.
        _filaActual = FilaTablaEncabezados;

        // Fila 7: Encabezados de la tabla (fondo azul oscuro #4472C4, texto blanco)
        var columnaActual = ColumnaInicioContenido;
        foreach (var propiedad in propiedades)
        {
            var nombreColumna = ObtenerNombreColumna(propiedad.Name, columnMappings);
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

        // Merge todo el bloque de cabecera (filas 2 a 5): título 2, sponsor 3, periodo 4, vacía 5
        if (columnas > 0)
        {
            _worksheet.Range(FilaCabeceraInicio, ColumnaInicioContenido, FilaCabeceraInicio, ultimaColumnaDatos).Merge();
            _worksheet.Range(FilaSponsor, ColumnaInicioContenido, FilaSponsor, ultimaColumnaDatos).Merge();
            _worksheet.Range(FilaPeriodo, ColumnaInicioContenido, FilaPeriodo, ultimaColumnaDatos).Merge();
            _worksheet.Range(FilaCabeceraFin, ColumnaInicioContenido, FilaCabeceraFin, ultimaColumnaDatos).Merge();

            // Borde exterior del bloque cabecera (filas 2-5); la parte baja del borde va en la fila 5
            var rangoCabecera = _worksheet.Range(FilaCabeceraInicio, ColumnaInicioContenido, FilaCabeceraFin, ultimaColumnaDatos);
            rangoCabecera.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            rangoCabecera.Style.Border.OutsideBorderColor = _colorBordeCabecera;
            rangoCabecera.Style.Border.InsideBorder = XLBorderStyleValues.None;

            // Ocultar la línea entre filas (2-3, 3-4, 4-5): bordes internos en blanco
            for (var f = FilaCabeceraInicio; f < FilaCabeceraFin; f++)
            {
                var filaInferior = _worksheet.Range(f, ColumnaInicioContenido, f, ultimaColumnaDatos);
                filaInferior.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                filaInferior.Style.Border.BottomBorderColor = _colorBlanco;
                var filaSiguiente = _worksheet.Range(f + 1, ColumnaInicioContenido, f + 1, ultimaColumnaDatos);
                filaSiguiente.Style.Border.TopBorder = XLBorderStyleValues.Thin;
                filaSiguiente.Style.Border.TopBorderColor = _colorBlanco;
            }
        }

        _worksheet.Row(_filaActual).Height = 20;
        _filaActual++;

        // Filas de datos (desde columna B)
        foreach (var item in data)
        {
            columnaActual = ColumnaInicioContenido;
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

        // AutoFiltro en toda la tabla (fila 7 = encabezados hasta última fila de datos)
        var ultimaFilaTabla = _filaActual - 1;
        if (columnas > 0 && ultimaFilaTabla >= FilaTablaEncabezados)
        {
            _worksheet.Range(FilaTablaEncabezados, ColumnaInicioContenido, ultimaFilaTabla, ultimaColumnaDatos).SetAutoFilter();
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

