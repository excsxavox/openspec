using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Un renglón de la vista «Ventas realizadas» por vendedor y agencia (<c>POST .../incentivos-por-puntos/consultar-agencias</c>).
/// </summary>
public class IncentivosPorPuntosConsultarAgenciasVentasRealizadasFilaDto
{
    /// <summary>Identificación del vendedor (cédula u otro documento); si no hay dato de usuarios, el GUID en texto.</summary>
    public string IdentificacionVendedor { get; set; } = string.Empty;

    /// <summary>Nombre completo del vendedor.</summary>
    public string? NombreVendedor { get; set; }

    /// <summary>Perfil o rol en zonificación (p. ej. <c>VENDEDOR</c>).</summary>
    public string? Perfil { get; set; }

    /// <summary>
    /// Texto compuesto para la columna «Agencia»: nombre del lugar y vigencia <c>(yyyy-MM-dd - yyyy-MM-dd)</c> cuando exista en zonificación.
    /// </summary>
    public string Agencia { get; set; } = string.Empty;

    /// <summary>Puntos vendidos en el alcance del reporte.</summary>
    public decimal PuntosVendidos { get; set; }

    /// <summary>Puntos no cobrados.</summary>
    public decimal PuntosNoCobrados { get; set; }

    /// <summary>Puntos cobrados en el mes / período analizado.</summary>
    public decimal PuntosCobrados { get; set; }

    /// <summary>Puntos cobrados correspondientes a ventas de meses anteriores.</summary>
    public decimal PuntosCobradosMesesAnteriores { get; set; }

    /// <summary>Puntos no digitalizados.</summary>
    public decimal PuntosNoDigitalizados { get; set; }

    /// <summary>
    /// Mapea el detalle del caso de uso al contrato expuesto por esta API.
    /// </summary>
    /// <param name="fila">Fila de dominio enriquecida (usuarios, lugar, zonificación).</param>
    /// <returns>DTO listo para serialización JSON.</returns>
    public static IncentivosPorPuntosConsultarAgenciasVentasRealizadasFilaDto DesdeDominio(IncentivoVentaRealizadaEjecutivoDto fila)
    {
        ArgumentNullException.ThrowIfNull(fila);
        var identificacion = !string.IsNullOrWhiteSpace(fila.IdentificacionVendedor)
            ? fila.IdentificacionVendedor.Trim()
            : fila.IdVendedor;
        return new IncentivosPorPuntosConsultarAgenciasVentasRealizadasFilaDto
        {
            IdentificacionVendedor = identificacion,
            NombreVendedor = fila.NombreVendedor,
            Perfil = fila.Perfil,
            Agencia = FormatearTextoAgencia(fila),
            PuntosVendidos = fila.PuntosVendidos,
            PuntosNoCobrados = fila.PuntosNoCobrados,
            PuntosCobrados = fila.PuntosCobrados,
            PuntosCobradosMesesAnteriores = fila.PuntosCobradosMesesAnteriores,
            PuntosNoDigitalizados = fila.PuntosNoDigitalizados
        };
    }

    private static string FormatearTextoAgencia(IncentivoVentaRealizadaEjecutivoDto fila)
    {
        var nombre = string.IsNullOrWhiteSpace(fila.NombreAgencia) ? string.Empty : fila.NombreAgencia.Trim();
        var tieneDesde = fila.ZonificacionVigenciaDesde.HasValue;
        var tieneHasta = fila.ZonificacionVigenciaHasta.HasValue;
        if (!tieneDesde && !tieneHasta)
        {
            return nombre;
        }

        var desdeTexto = tieneDesde
            ? fila.ZonificacionVigenciaDesde!.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)
            : string.Empty;
        var hastaTexto = tieneHasta
            ? fila.ZonificacionVigenciaHasta!.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)
            : string.Empty;
        var rango = $"({desdeTexto} - {hastaTexto})";
        return string.IsNullOrEmpty(nombre) ? rango : $"{nombre} {rango}";
    }
}
