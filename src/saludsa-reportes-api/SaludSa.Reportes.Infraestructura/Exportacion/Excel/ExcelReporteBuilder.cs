using System.Linq;
using System.Reflection;
using ClosedXML.Excel;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Utilities;

namespace Reportes.Infraestructura.Exportacion.Excel;

/// <summary>
/// Builder para construir reportes en formato Excel usando ClosedXML.
/// El logo se inserta con ClosedXML sin depender de System.Drawing (compatible con más entornos).
/// </summary>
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
    private readonly XLColor _colorBordeCabecera = XLColor.FromHtml("#D9D9D9");
    private DateTime? _fechaDesde;
    private DateTime? _fechaHasta;
    private readonly ILogger<ExcelReporteBuilder> _logger;

    /// <summary>
    /// Crea un nuevo builder con un libro y hoja "Reporte" listos para usar.
    /// </summary>
    public ExcelReporteBuilder(ILogger<ExcelReporteBuilder> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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
    /// Agrega el logo del reporte (opcional); se inserta al construir la tabla, dentro del header a la derecha.
    /// Se guardan solo los bytes para no depender de System.Drawing en la inserción (compatible con más entornos).
    /// </summary>
    public void AddLogo(byte[]? logo)
    {
        if (logo == null || logo.Length == 0)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("[Logo] AddLogo: logo null o vacío, no se guarda");
            }
            return;
        }
        _logoBytes = logo;
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("[Logo] AddLogo: guardados {Length} bytes para insertar en la tabla", logo.Length);
        }
    }

    private byte[]? _logoBytes;
    private string? _nombreSponsor;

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

        // Obtener todas las propiedades públicas y filtrar las que tienen [JsonIgnore]
        var todasLasPropiedades = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var propiedades = todasLasPropiedades
            .Where(p => !p.GetCustomAttributes(typeof(System.Text.Json.Serialization.JsonIgnoreAttribute), false).Any())
            .ToArray();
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

    /// <summary>Columna donde se coloca el logo izquierdo (B).</summary>
    private const int ColumnaLogo = 2;

    /// <summary>
    /// Escribe fila 3 (sponsor) y fila 4 (periodo). Logo izq en B, texto en B (centrado en merge B a N-1), logo der en última col.
    /// </summary>
    /// <param name="ultimaColumnaDatos">Última columna del contenido del reporte.</param>
    private void EscribirFilaSponsorYPeriodo(int ultimaColumnaDatos)
    {
        var celdaSponsor = _worksheet.Cell(FilaSponsor, ColumnaInicioContenido);
        if (_logoBytes != null && _logoBytes.Length > 0)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("[Logo] EscribirFilaSponsorYPeriodo: insertando imagen fila 3 izquierda y derecha, {Length} bytes", _logoBytes.Length);
            }
            try
            {
                // Logo izquierda en fila 3, columna B
                var logoStreamIzq = new MemoryStream(_logoBytes.Length);
                logoStreamIzq.Write(_logoBytes, 0, _logoBytes.Length);
                logoStreamIzq.Position = 0;
                _worksheet.AddPicture(logoStreamIzq)
                    .MoveTo(_worksheet.Cell(FilaSponsor, ColumnaLogo))
                    .WithSize(100, 50);

                // Logo derecha en fila 3, última columna
                var logoStreamDer = new MemoryStream(_logoBytes.Length);
                logoStreamDer.Write(_logoBytes, 0, _logoBytes.Length);
                logoStreamDer.Position = 0;
                _worksheet.AddPicture(logoStreamDer)
                    .MoveTo(_worksheet.Cell(FilaSponsor, ultimaColumnaDatos))
                    .WithSize(100, 50);

                celdaSponsor = _worksheet.Cell(FilaSponsor, ColumnaInicioContenido);
                _logger.LogInformation("[Logo] EscribirFilaSponsorYPeriodo: imagen insertada a izquierda y derecha");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[Logo] EscribirFilaSponsorYPeriodo: error al insertar imagen en Excel, se continúa sin logo");
            }
        }
        else
        {
            _logger.LogInformation("[Logo] EscribirFilaSponsorYPeriodo: _logoBytes es null o vacío, no se inserta imagen");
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
    /// Aplica merge y borde al bloque de cabecera (filas 2-5). Texto centrado en todo el ancho (B a penúltima); logo der en última col.
    /// Layout: fila 2 título B a N-1 centrado; fila 3 logo izq en B, texto sponsor B a N-1 centrado, logo der en N; fila 4 periodo B a N-1 centrado; fila 5 vacía.
    /// </summary>
    private void AplicarMergeYBordeCabecera(int ultimaColumnaDatos, int columnas)
    {
        if (columnas <= 0)
        {
            return;
        }

        var columnaFinTexto = Math.Max(ColumnaInicioContenido, ultimaColumnaDatos - 1);

        // Texto: merge desde B hasta penúltima columna en filas 2, 3, 4, 5 (centrado en todo el ancho del header)
        _worksheet.Range(FilaCabeceraInicio, ColumnaInicioContenido, FilaCabeceraInicio, columnaFinTexto).Merge();
        _worksheet.Range(FilaSponsor, ColumnaInicioContenido, FilaSponsor, columnaFinTexto).Merge();
        _worksheet.Range(FilaPeriodo, ColumnaInicioContenido, FilaPeriodo, columnaFinTexto).Merge();
        _worksheet.Range(FilaCabeceraFin, ColumnaInicioContenido, FilaCabeceraFin, columnaFinTexto).Merge();
        // Última columna (derecha): merged para logo
        _worksheet.Range(FilaCabeceraInicio, ultimaColumnaDatos, FilaCabeceraFin, ultimaColumnaDatos).Merge();

        // Centrar título, sponsor y periodo en todo el ancho (B a N-1)
        _worksheet.Range(FilaCabeceraInicio, ColumnaInicioContenido, FilaCabeceraInicio, columnaFinTexto).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        _worksheet.Range(FilaCabeceraInicio, ColumnaInicioContenido, FilaCabeceraInicio, columnaFinTexto).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        _worksheet.Range(FilaSponsor, ColumnaInicioContenido, FilaSponsor, columnaFinTexto).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        _worksheet.Range(FilaSponsor, ColumnaInicioContenido, FilaSponsor, columnaFinTexto).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        _worksheet.Range(FilaPeriodo, ColumnaInicioContenido, FilaPeriodo, columnaFinTexto).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        _worksheet.Range(FilaPeriodo, ColumnaInicioContenido, FilaPeriodo, columnaFinTexto).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

        // Borde del bloque completo (desde B hasta última columna)
        var columnaFinCabecera = Math.Max(ultimaColumnaDatos, columnaFinTexto);
        var rangoCabecera = _worksheet.Range(FilaCabeceraInicio, ColumnaInicioContenido, FilaCabeceraFin, columnaFinCabecera);
        rangoCabecera.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        rangoCabecera.Style.Border.OutsideBorderColor = _colorBordeCabecera;
        rangoCabecera.Style.Border.InsideBorder = XLBorderStyleValues.None;

        for (var f = FilaCabeceraInicio; f < FilaCabeceraFin; f++)
        {
            _worksheet.Range(f, ColumnaInicioContenido, f, columnaFinCabecera).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            _worksheet.Range(f, ColumnaInicioContenido, f, columnaFinCabecera).Style.Border.BottomBorderColor = _colorBlanco;
            _worksheet.Range(f + 1, ColumnaInicioContenido, f + 1, columnaFinCabecera).Style.Border.TopBorder = XLBorderStyleValues.Thin;
            _worksheet.Range(f + 1, ColumnaInicioContenido, f + 1, columnaFinCabecera).Style.Border.TopBorderColor = _colorBlanco;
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

        var fechaNula = valor as DateTime?;
        if (fechaNula.HasValue)
        {
            dataCell.Value = fechaNula.Value;
            dataCell.Style.DateFormat.Format = "dd/MM/yyyy";
            return;
        }

        if (valor is decimal decimalValor)
        {
            dataCell.Value = decimalValor;
            dataCell.Style.NumberFormat.Format = "#,##0.00";
            return;
        }

        var decimalNulo = valor as decimal?;
        if (decimalNulo.HasValue)
        {
            dataCell.Value = decimalNulo.Value;
            dataCell.Style.NumberFormat.Format = "#,##0.00";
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

