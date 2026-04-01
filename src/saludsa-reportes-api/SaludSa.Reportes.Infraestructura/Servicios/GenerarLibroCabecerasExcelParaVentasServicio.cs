using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Exportacion.Excel;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Parámetros de una hoja al generar un libro solo con cabecera corporativa para consumo desde Ventas vía gRPC.
/// </summary>
/// <param name="NombreHoja">Nombre de la pestaña en Excel.</param>
/// <param name="TituloReporte">Título mostrado en la cabecera.</param>
/// <param name="NumeroColumnasAnchoCuerpo">Ancho en columnas del cuerpo (fusiones y borde de cabecera).</param>
public sealed record GenerarLibroCabecerasHojaEntrada(
    string NombreHoja,
    string TituloReporte,
    int NumeroColumnasAnchoCuerpo);

/// <summary>
/// Entrada del caso de uso de generación de libro con cabeceras múltiples.
/// </summary>
/// <param name="Hojas">Definición por hoja (orden: primera hoja = hoja principal del libro).</param>
/// <param name="FechaDesde">Inicio de período (opcional).</param>
/// <param name="FechaHasta">Fin de período (opcional).</param>
/// <param name="SponsorId">Identificador para resolver nombre y logo del sponsor en Reportes.</param>
/// <param name="FiltrosVertical">Filtros en columna vertical (etiqueta + valor), mismo estilo que export estándar.</param>
/// <param name="LayoutTipoDetalleInternacional">Si es true, alinea columnas y logos como el detalle internacional.</param>
public sealed record GenerarLibroCabecerasEntrada(
    IReadOnlyList<GenerarLibroCabecerasHojaEntrada> Hojas,
    DateTime? FechaDesde,
    DateTime? FechaHasta,
    string? SponsorId,
    IReadOnlyList<(string Etiqueta, string Valor)> FiltrosVertical,
    bool LayoutTipoDetalleInternacional);

/// <summary>
/// Posición donde Ventas debe empezar a escribir la tabla de datos (1-based).
/// </summary>
/// <param name="NombreHoja">Nombre de la pestaña.</param>
/// <param name="FilaInicioContenido">Fila del primer encabezado de columna de la tabla.</param>
/// <param name="ColumnaInicioContenido">Columna inicial del cuerpo.</param>
public sealed record GenerarLibroCabecerasPosicionHoja(
    string NombreHoja,
    int FilaInicioContenido,
    int ColumnaInicioContenido);

/// <summary>
/// Resultado: bytes del libro y posiciones por hoja.
/// </summary>
/// <param name="LibroExcel">Contenido <c>.xlsx</c>.</param>
/// <param name="Posiciones">Un elemento por cada hoja solicitada, en el mismo orden.</param>
public sealed record ResultadoGenerarLibroCabeceras(
    byte[] LibroExcel,
    IReadOnlyList<GenerarLibroCabecerasPosicionHoja> Posiciones);

/// <summary>
/// Construye un libro Excel con cabecera corporativa (<see cref="ExcelReporteBuilder"/>) sin datos, para completar desde Ventas.
/// </summary>
public sealed class GenerarLibroCabecerasExcelParaVentasServicio
{
    private readonly ExcelReporteBuilder _excelBuilder;
    private readonly IObtenerDatosSponsorParaReporteServicio _obtenerDatosSponsor;

    /// <summary>
    /// Inicializa el servicio.
    /// </summary>
    public GenerarLibroCabecerasExcelParaVentasServicio(
        ExcelReporteBuilder excelBuilder,
        IObtenerDatosSponsorParaReporteServicio obtenerDatosSponsor)
    {
        _excelBuilder = excelBuilder ?? throw new ArgumentNullException(nameof(excelBuilder));
        _obtenerDatosSponsor = obtenerDatosSponsor ?? throw new ArgumentNullException(nameof(obtenerDatosSponsor));
    }

    /// <summary>
    /// Genera el libro y devuelve las filas/columnas donde comienza el cuerpo en cada hoja.
    /// </summary>
    public async Task<ResultadoGenerarLibroCabeceras> GenerarAsync(
        GenerarLibroCabecerasEntrada entrada,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);
        if (entrada.Hojas.Count == 0)
        {
            throw new ArgumentException("Debe indicarse al menos una hoja.", nameof(entrada));
        }

        foreach (var h in entrada.Hojas)
        {
            if (string.IsNullOrWhiteSpace(h.NombreHoja))
            {
                throw new ArgumentException("Cada hoja debe tener nombre.", nameof(entrada));
            }

            if (string.IsNullOrWhiteSpace(h.TituloReporte))
            {
                throw new ArgumentException("Cada hoja debe tener título de reporte.", nameof(entrada));
            }

            if (h.NumeroColumnasAnchoCuerpo <= 0)
            {
                throw new ArgumentException("El ancho en columnas del cuerpo debe ser mayor que cero.", nameof(entrada));
            }
        }

        if (entrada.LayoutTipoDetalleInternacional)
        {
            AplicarConfiguracionLayoutDetalleInternacional();
        }

        var (nombreSponsor, logoSponsor) = await ObtenerNombreYLogoSponsorSiAplicaAsync(
            entrada.SponsorId,
            cancellationToken).ConfigureAwait(false);

        var filtrosLista = entrada.FiltrosVertical.Count > 0
            ? entrada.FiltrosVertical
            : Array.Empty<(string Etiqueta, string Valor)>();

        var posiciones = new List<GenerarLibroCabecerasPosicionHoja>(entrada.Hojas.Count);

        for (var i = 0; i < entrada.Hojas.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var hoja = entrada.Hojas[i];
            if (i > 0)
            {
                _excelBuilder.AgregarNuevaHoja(hoja.NombreHoja);
            }
            else
            {
                _excelBuilder.RenombrarHojaActiva(hoja.NombreHoja);
            }

            _excelBuilder.AddHeader(hoja.TituloReporte.Trim(), entrada.FechaDesde, entrada.FechaHasta);
            if (logoSponsor is { Length: > 0 })
            {
                _excelBuilder.AddLogo(logoSponsor);
            }

            if (!string.IsNullOrWhiteSpace(nombreSponsor))
            {
                _excelBuilder.AddSponsorNombre(nombreSponsor);
            }

            _excelBuilder.SetFiltrosProductosYZonificacion(null, null, null, filtrosLista);

            var filaCuerpo = _excelBuilder.PrepararCabeceraEstandarSinTabla(hoja.NumeroColumnasAnchoCuerpo);
            var colInicio = _excelBuilder.ObtenerColumnaInicioContenidoExportacion();
            _excelBuilder.RecalcularAlturaFilasFiltrosCabecera(hoja.NumeroColumnasAnchoCuerpo);

            posiciones.Add(new GenerarLibroCabecerasPosicionHoja(hoja.NombreHoja, filaCuerpo, colInicio));
        }

        var bytes = _excelBuilder.Build();
        return new ResultadoGenerarLibroCabeceras(bytes, posiciones);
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

    private void AplicarConfiguracionLayoutDetalleInternacional()
    {
        _excelBuilder.ConfigurarColumnaInicioContenidoExportacion(3);
        _excelBuilder.ConfigurarColumnaLogoIzquierdoCabecera(true);
        _excelBuilder.ConfigurarLogosInsetUnaColumnaRecuadro(true);
    }
}
