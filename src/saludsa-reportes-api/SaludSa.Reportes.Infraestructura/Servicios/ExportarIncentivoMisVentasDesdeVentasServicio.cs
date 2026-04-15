using System.Globalization;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using ClosedXML.Excel;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Exportacion.Excel;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Genera el Excel de «Tabla de Incentivos» (mis ventas) a partir del JSON devuelto por Ventas vía gRPC.
/// </summary>
public sealed partial class ExportarIncentivoMisVentasDesdeVentasServicio
{
    private const string NombreHoja = "Tabla de incentivos";
    private const string TituloReporte = "Tabla de Incentivos";
    private const string TituloTarjetaComisionMeta = "Comisión de cumplimiento de meta mensual";
    private const string TituloTarjetaValorProducto = "Valor por producto (puntos)";
    private const string TextoPolizaCobrada = "1 póliza cobrada =";
    private const string EncabezadoConceptoCalculo = "CONCEPTO DE CÁLCULO";
    private const string FormatoDecimal = "#,##0.00";
    private const string FormatoEntero = "#,##0";
    private const string FormatoMonedaUsd = "\"USD\" #,##0.00";
    private const string MensajeErrorExportar = "Error al exportar incentivo mis ventas en Reportes.";
    private const string ValorFiltroTodos = "Todos";

    private static readonly JsonSerializerOptions OpcionesJsonDeserializacion = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ExcelReporteBuilder _excelBuilder;
    private readonly IObtenerDatosSponsorParaReporteServicio _obtenerDatosSponsor;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el servicio de exportación.
    /// </summary>
    public ExportarIncentivoMisVentasDesdeVentasServicio(
        ExcelReporteBuilder excelBuilder,
        IObtenerDatosSponsorParaReporteServicio obtenerDatosSponsor,
        ILoggerPort loggerEventGrid)
    {
        _excelBuilder = excelBuilder ?? throw new ArgumentNullException(nameof(excelBuilder));
        _obtenerDatosSponsor = obtenerDatosSponsor ?? throw new ArgumentNullException(nameof(obtenerDatosSponsor));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Construye el libro Excel con cabecera estándar (logos), tarjetas de referencia y tabla por meses.
    /// </summary>
    public async Task<byte[]> ExportarAsync(
        string datosJson,
        string filtrosJson,
        DateTime? fechaDesde,
        DateTime? fechaHasta,
        string? sponsorId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            ConfigurarLayout();
            var datos = DeserializarRaiz(datosJson);
            var columnasMes = datos.ColumnasMes ?? [];
            var numColumnasCuerpo = Math.Max(8, 1 + columnasMes.Count);
            var filasConcepto = ObtenerFilasConcepto(datos, columnasMes);
            var filtros = DeserializarFiltros(filtrosJson);
            var (nombreSponsor, logoSponsor) = await ObtenerNombreYLogoSponsorSiAplicaAsync(sponsorId, cancellationToken)
                .ConfigureAwait(false);
            var nombreMostrar = !string.IsNullOrWhiteSpace(nombreSponsor)
                ? nombreSponsor
                : datos.Cabecera?.SponsorNombre ?? string.Empty;
            var fechaDesdeFinal = fechaDesde ?? datos.Cabecera?.FechaInicio;
            var fechaHastaFinal = fechaHasta ?? datos.Cabecera?.FechaFin;

            _excelBuilder.RenombrarHojaActiva(NombreHoja);
            _excelBuilder.AddHeader(TituloReporte, fechaDesdeFinal, fechaHastaFinal);
            if (logoSponsor is { Length: > 0 })
            {
                _excelBuilder.AddLogo(logoSponsor);
            }

            if (!string.IsNullOrWhiteSpace(nombreMostrar))
            {
                _excelBuilder.AddSponsorNombre(nombreMostrar);
            }

            _excelBuilder.SetFiltrosProductosYZonificacion(
                null,
                null,
                null,
                ConstruirFiltrosVerticales(datos.Cabecera, filtros));

            var filaContenido = _excelBuilder.PrepararCabeceraEstandarSinTabla(numColumnasCuerpo);
            var hoja = _excelBuilder.ObtenerHojaActivaParaContenidoAdicional();
            var colInicio = _excelBuilder.ObtenerColumnaInicioContenidoExportacion();
            var filaActual = EscribirBloquesReferencia(hoja, filaContenido, colInicio, datos, numColumnasCuerpo);
            EscribirTablaPrincipal(hoja, filaActual, colInicio, columnasMes, filasConcepto);

            return _excelBuilder.Build();
        }
        catch (Exception ex)
        {
            if (ex is ErrorOperacionException errorOperacion)
            {
                ExceptionDispatchInfo.Capture(errorOperacion).Throw();
            }

            _loggerEventGrid.Error(MensajeErrorExportar, ex);
            throw new ErrorOperacionException(MensajeErrorExportar, ex);
        }
        finally
        {
            RestaurarLayout();
        }
    }

    private static IncentivoMisVentasRaizJson DeserializarRaiz(string datosJson)
    {
        if (string.IsNullOrWhiteSpace(datosJson))
        {
            return new IncentivoMisVentasRaizJson();
        }

        return JsonSerializer.Deserialize<IncentivoMisVentasRaizJson>(datosJson, OpcionesJsonDeserializacion)
               ?? new IncentivoMisVentasRaizJson();
    }

    private static Dictionary<string, string> DeserializarFiltros(string filtrosJson)
    {
        if (string.IsNullOrWhiteSpace(filtrosJson))
        {
            return [];
        }

        return JsonSerializer.Deserialize<Dictionary<string, string>>(filtrosJson, OpcionesJsonDeserializacion)
               ?? [];
    }

    private async Task<(string? NombreSponsor, byte[]? LogoBytes)> ObtenerNombreYLogoSponsorSiAplicaAsync(
        string? sponsorId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sponsorId))
        {
            return (null, null);
        }

        return await _obtenerDatosSponsor.ObtenerNombreYLogoAsync(sponsorId, cancellationToken).ConfigureAwait(false);
    }

    private static List<(string Etiqueta, string Valor)> ConstruirFiltrosVerticales(
        IncentivoMisVentasCabeceraJson? cabecera,
        IReadOnlyDictionary<string, string> filtrosAgencia)
    {
        var lista = new List<(string Etiqueta, string Valor)>();
        if (cabecera != null)
        {
            if (!string.IsNullOrWhiteSpace(cabecera.SponsorNombre))
            {
                lista.Add(("Sponsor", cabecera.SponsorNombre.Trim()));
            }

            if (!string.IsNullOrWhiteSpace(cabecera.UbicacionTexto))
            {
                lista.Add(("Ubicación", cabecera.UbicacionTexto.Trim()));
            }

            var periodo = ConstruirTextoPeriodoCabecera(cabecera);
            if (!string.IsNullOrWhiteSpace(periodo))
            {
                lista.Add(("Periodo", periodo));
            }
        }

        foreach (var kv in filtrosAgencia.OrderBy(f => f.Key, StringComparer.OrdinalIgnoreCase))
        {
            var etiqueta = string.IsNullOrWhiteSpace(kv.Key)
                ? kv.Key
                : FormatoTexto.ConvertirAFormatoEncabezado(kv.Key);
            var valor = string.IsNullOrWhiteSpace(kv.Value) ? ValorFiltroTodos : kv.Value;
            lista.Add((etiqueta, valor));
        }

        return lista;
    }

    private static string ConstruirTextoPeriodoCabecera(IncentivoMisVentasCabeceraJson cabecera)
    {
        var cultura = CultureInfo.GetCultureInfo("es-ES");
        var partes = new List<string>();
        if (!string.IsNullOrWhiteSpace(cabecera.PeriodoTexto))
        {
            partes.Add(cabecera.PeriodoTexto.Trim());
        }

        if (cabecera.FechaInicio.HasValue && cabecera.FechaFin.HasValue)
        {
            partes.Add(
                $"{cabecera.FechaInicio.Value.ToString("d", cultura)} - {cabecera.FechaFin.Value.ToString("d", cultura)}");
        }

        return partes.Count == 0 ? string.Empty : string.Join(' ', partes);
    }

    private static List<IncentivoMisVentasConceptoFilaExportacion> ObtenerFilasConcepto(
        IncentivoMisVentasRaizJson datos,
        IReadOnlyList<IncentivoMisVentasColumnaMesJson> columnasMes)
    {
        if (datos.ConceptosCalculo is { Count: > 0 })
        {
            return datos.ConceptosCalculo
                .Select(c => MapearConceptoDesdeClaveValor(c, columnasMes))
                .ToList();
        }

        return AplanarDesdeSecciones(datos.Secciones, columnasMes);
    }

    private static IncentivoMisVentasConceptoFilaExportacion MapearConceptoDesdeClaveValor(
        IncentivoMisVentasConceptoCalculoJson concepto,
        IReadOnlyList<IncentivoMisVentasColumnaMesJson> columnasMes)
    {
        var mapa = concepto.ValoresPorMes ?? new Dictionary<string, IncentivoMisVentasCeldaJson>(StringComparer.OrdinalIgnoreCase);
        var celdas = columnasMes
            .Select(cm => mapa.TryGetValue(cm.Clave, out var celda) ? celda : null)
            .ToList();
        return new IncentivoMisVentasConceptoFilaExportacion
        {
            ConceptoCalculo = concepto.ConceptoCalculo ?? string.Empty,
            FormatoValores = string.IsNullOrWhiteSpace(concepto.FormatoValores) ? "decimal" : concepto.FormatoValores,
            CeldasOrdenadasPorMes = celdas
        };
    }

    /// <summary>
    /// Aplana secciones ordenadas y sus líneas en filas de exportación, alineando celdas al número de columnas de mes.
    /// </summary>
    private static List<IncentivoMisVentasConceptoFilaExportacion> AplanarDesdeSecciones(
        List<IncentivoMisVentasSeccionJson>? secciones,
        IReadOnlyList<IncentivoMisVentasColumnaMesJson> columnasMes)
    {
        if (secciones == null || secciones.Count == 0)
        {
            return [];
        }

        var numeroColumnasMes = columnasMes.Count;
        return secciones
            .OrderBy(s => s.Orden)
            .Where(s => s.Lineas != null)
            .SelectMany(s => s.Lineas!)
            .Select(linea => MapearLineaMetricaAConceptoFila(linea, numeroColumnasMes))
            .ToList();
    }

    /// <summary>
    /// Construye una lista de celdas con la misma longitud que las columnas de mes (relleno con nulos si faltan valores).
    /// </summary>
    private static List<IncentivoMisVentasCeldaJson?> ConstruirCeldasAlineadasAMeses(
        IReadOnlyList<IncentivoMisVentasCeldaJson>? celdasPorMes,
        int numeroColumnasMes)
    {
        var listaCeldas = celdasPorMes ?? [];
        var celdas = new List<IncentivoMisVentasCeldaJson?>(numeroColumnasMes);
        for (var i = 0; i < numeroColumnasMes; i++)
        {
            celdas.Add(i < listaCeldas.Count ? listaCeldas[i] : null);
        }

        return celdas;
    }

    /// <summary>
    /// Mapea una línea de métrica de sección a la fila de concepto usada al escribir el Excel.
    /// </summary>
    private static IncentivoMisVentasConceptoFilaExportacion MapearLineaMetricaAConceptoFila(
        IncentivoMisVentasLineaMetricaJson linea,
        int numeroColumnasMes)
    {
        var celdas = ConstruirCeldasAlineadasAMeses(linea.CeldasPorMes, numeroColumnasMes);
        return new IncentivoMisVentasConceptoFilaExportacion
        {
            ConceptoCalculo = linea.ConceptoCalculo ?? string.Empty,
            FormatoValores = string.IsNullOrWhiteSpace(linea.FormatoValores) ? "decimal" : linea.FormatoValores,
            CeldasOrdenadasPorMes = celdas
        };
    }

    private static int EscribirBloquesReferencia(
        IXLWorksheet hoja,
        int filaInicio,
        int colInicio,
        IncentivoMisVentasRaizJson datos,
        int numColumnasCuerpo)
    {
        var fila = filaInicio;
        fila = EscribirTituloSubbloque(hoja, fila, colInicio, numColumnasCuerpo, TituloTarjetaComisionMeta);
        var tramos = (datos.TramosComisionMetaMensual ?? [])
            .OrderBy(t => t.Orden)
            .ToList();
        if (tramos.Count == 0)
        {
            fila = EscribirCeldaTexto(hoja, fila, colInicio, "Sin tramos configurados para el periodo.");
        }
        else
        {
            foreach (var t in tramos)
            {
                EscribirCeldaTexto(hoja, fila, colInicio, t.Etiqueta ?? string.Empty);
                var celdaMonto = hoja.Cell(fila, colInicio + 1);
                celdaMonto.Value = t.MontoUsd;
                celdaMonto.Style.NumberFormat.Format = FormatoMonedaUsd;
                AplicarEstiloCeldaDatos(celdaMonto);
                fila++;
            }
        }

        fila += 2;
        fila = EscribirTituloSubbloque(hoja, fila, colInicio, numColumnasCuerpo, TituloTarjetaValorProducto);
        var refs = (datos.ReferenciasPuntosPorProducto ?? []).OrderBy(r => r.Orden).ToList();
        if (refs.Count == 0)
        {
            fila = EscribirCeldaTexto(hoja, fila, colInicio, "Sin referencias de puntos por producto.");
        }
        else
        {
            foreach (var r in refs)
            {
                var celdaNombre = hoja.Cell(fila, colInicio);
                celdaNombre.Value = r.NombreProducto ?? string.Empty;
                AplicarEstiloCeldaDatos(celdaNombre);
                var celdaRegla = hoja.Cell(fila, colInicio + 1);
                celdaRegla.Value = TextoPolizaCobrada;
                AplicarEstiloCeldaDatos(celdaRegla);
                var celdaPts = hoja.Cell(fila, colInicio + 2);
                celdaPts.Value = r.Puntos;
                celdaPts.Style.NumberFormat.Format = FormatoEntero;
                AplicarEstiloCeldaDatos(celdaPts);
                fila++;
            }
        }

        return fila + 2;
    }

    private static int EscribirTituloSubbloque(IXLWorksheet hoja, int fila, int colInicio, int numColumnas, string titulo)
    {
        var colFin = colInicio + numColumnas - 1;
        var rango = hoja.Range(fila, colInicio, fila, colFin);
        rango.Merge();
        var celda = hoja.Cell(fila, colInicio);
        celda.Value = titulo;
        celda.Style.Font.Bold = true;
        celda.Style.Font.FontColor = XLColor.White;
        celda.Style.Fill.BackgroundColor = XLColor.FromHtml("#4472C4");
        celda.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        celda.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        return fila + 1;
    }

    private static int EscribirCeldaTexto(IXLWorksheet hoja, int fila, int col, string texto)
    {
        var celda = hoja.Cell(fila, col);
        celda.Value = texto;
        AplicarEstiloCeldaDatos(celda);
        return fila + 1;
    }

    private static void EscribirTablaPrincipal(
        IXLWorksheet hoja,
        int filaInicio,
        int colInicio,
        IReadOnlyList<IncentivoMisVentasColumnaMesJson> columnasMes,
        IReadOnlyList<IncentivoMisVentasConceptoFilaExportacion> filasConcepto)
    {
        var encabezados = new List<string> { EncabezadoConceptoCalculo };
        encabezados.AddRange(columnasMes.Select(c => (c.EtiquetaMes ?? c.Clave).ToUpperInvariant()));
        EscribirFilaEncabezadosTabla(hoja, filaInicio, colInicio, encabezados.ToArray());
        var fila = filaInicio + 1;
        foreach (var concepto in filasConcepto)
        {
            var col = colInicio;
            var celdaConcepto = hoja.Cell(fila, col++);
            celdaConcepto.Value = concepto.ConceptoCalculo;
            AplicarEstiloCeldaDatos(celdaConcepto);
            for (var i = 0; i < columnasMes.Count; i++)
            {
                var celda = hoja.Cell(fila, col++);
                EscribirValorCeldaMetrica(celda, concepto.FormatoValores, i < concepto.CeldasOrdenadasPorMes.Count ? concepto.CeldasOrdenadasPorMes[i] : null);
            }

            AplicarBordesFila(hoja, fila, colInicio, encabezados.Count);
            fila++;
        }

        if (filasConcepto.Count > 0)
        {
            hoja.Range(filaInicio, colInicio, fila - 1, colInicio + encabezados.Count - 1).SetAutoFilter();
        }
    }

    private static void EscribirFilaEncabezadosTabla(IXLWorksheet worksheet, int fila, int colInicio, string[] encabezados)
    {
        for (var i = 0; i < encabezados.Length; i++)
        {
            var cell = worksheet.Cell(fila, colInicio + i);
            cell.Value = encabezados[i];
            cell.Style.Font.FontName = "Calibri";
            cell.Style.Font.FontSize = 11;
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0073cf");
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Border.TopBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.RightBorder = XLBorderStyleValues.Thin;
        }
    }

    private static void EscribirValorCeldaMetrica(IXLCell celda, string formatoValores, IncentivoMisVentasCeldaJson? celdaJson)
    {
        if (celdaJson != null && !string.IsNullOrEmpty(celdaJson.Texto))
        {
            celda.Value = celdaJson.Texto;
            AplicarEstiloCeldaDatos(celda);
            return;
        }

        if (celdaJson?.Numero is { } numero)
        {
            celda.Value = numero;
            AplicarFormatoNumerico(celda, formatoValores);
            AplicarEstiloCeldaDatos(celda);
            return;
        }

        celda.Value = string.Empty;
        AplicarEstiloCeldaDatos(celda);
    }

    private static void AplicarFormatoNumerico(IXLCell celda, string formatoValores)
    {
        var f = formatoValores?.Trim().ToLowerInvariant() ?? "decimal";
        celda.Style.NumberFormat.Format = f switch
        {
            "entero" => FormatoEntero,
            "moneda" => FormatoMonedaUsd,
            "porcentaje" => "0.00%",
            _ => FormatoDecimal
        };
    }

    private static void AplicarEstiloCeldaDatos(IXLCell celda)
    {
        celda.Style.Font.FontName = "Calibri";
        celda.Style.Font.FontSize = 11;
        celda.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        celda.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        celda.Style.Border.OutsideBorderColor = XLColor.Black;
    }

    private static void AplicarBordesFila(IXLWorksheet worksheet, int fila, int colInicio, int cantidadColumnas)
    {
        for (var i = 0; i < cantidadColumnas; i++)
        {
            var celda = worksheet.Cell(fila, colInicio + i);
            celda.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            celda.Style.Border.OutsideBorderColor = XLColor.Black;
        }
    }

    private void ConfigurarLayout()
    {
        _excelBuilder.ConfigurarColumnaInicioContenidoExportacion(3);
        _excelBuilder.ConfigurarColumnaLogoIzquierdoCabecera(true);
        _excelBuilder.ConfigurarLogosInsetUnaColumnaRecuadro(true);
    }

    private void RestaurarLayout()
    {
        _excelBuilder.ConfigurarLogosInsetUnaColumnaRecuadro(false);
        _excelBuilder.ConfigurarColumnaLogoIzquierdoCabecera(false);
        _excelBuilder.ConfigurarColumnaInicioContenidoExportacion(2);
    }
}
