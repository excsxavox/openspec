namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Representa una fila de la tabla de incentivos por agencia (un mes o la fila de totales).
/// </summary>
public class FilaTablaIncentivosPorAgenciaDto
{
    /// <summary>
    /// Etiqueta del mes (p. ej. <c>ENE - 2025</c>) o texto de totales.
    /// </summary>
    public string Mes { get; set; } = string.Empty;

    /// <summary>
    /// Cantidad de ejecutivos en el período mostrado.
    /// </summary>
    public int NumeroEjecutivos { get; set; }

    /// <summary>
    /// Meta del período.
    /// </summary>
    public decimal MetaPeriodo { get; set; }

    /// <summary>
    /// Ventas del período.
    /// </summary>
    public decimal VentasPeriodo { get; set; }

    /// <summary>
    /// Puntos cobrados en el período.
    /// </summary>
    public decimal PuntosCobradosPeriodo { get; set; }

    /// <summary>
    /// Puntos digitalizados del período.
    /// </summary>
    public decimal PuntosDigitalizadosPeriodo { get; set; }

    /// <summary>
    /// Cumplimiento formateado para la UI (p. ej. <c>87.78%</c>).
    /// </summary>
    public string Cumplimiento { get; set; } = string.Empty;

    /// <summary>
    /// Indica si la fila corresponde al renglón de totales agregados.
    /// </summary>
    public bool EsFilaTotales { get; set; }
}
