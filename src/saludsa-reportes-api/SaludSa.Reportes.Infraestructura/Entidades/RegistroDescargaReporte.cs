namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que registra cada descarga de reporte para asignar un secuencial único en el nombre del archivo.
/// </summary>
public class RegistroDescargaReporte
{
    /// <summary>
    /// Identificador único del registro.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Tipo o nombre del reporte exportado (ej.: Ventas, CuotasCobradas, Alertas).
    /// </summary>
    public string TipoReporte { get; set; } = string.Empty;

    /// <summary>
    /// Usuario que realizó la descarga.
    /// </summary>
    public string Usuario { get; set; } = string.Empty;

    /// <summary>
    /// Número secuencial para el nombre del archivo (por usuario, tipo de reporte y fecha).
    /// </summary>
    public int Secuencial { get; set; }

    /// <summary>
    /// Fecha y hora en que se realizó la descarga.
    /// </summary>
    public DateTime FechaDescarga { get; set; }

    /// <summary>
    /// Fecha desde del filtro aplicado (opcional).
    /// </summary>
    public DateTime? FechaDesdeFiltro { get; set; }

    /// <summary>
    /// Fecha hasta del filtro aplicado (opcional).
    /// </summary>
    public DateTime? FechaHastaFiltro { get; set; }
}
