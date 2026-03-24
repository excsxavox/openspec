using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Entidades;

/// <summary>
/// Implementación de <see cref="IReporte"/> para el reporte Detalle de Pagos Grupales (exportación Excel).
/// </summary>
public class ReporteDetallePagosGrupales : IReporte
{
    /// <inheritdoc />
    public string Titulo { get; }

    /// <inheritdoc />
    public byte[]? Logo { get; }

    /// <summary>
    /// Fecha desde del período del reporte (puede ser null para este reporte).
    /// </summary>
    public DateTime? FechaDesde { get; }

    /// <summary>
    /// Fecha hasta / fecha de corte del reporte.
    /// </summary>
    public DateTime? FechaHasta { get; }

    private readonly List<ReporteDetallePagosGrupalesItemDto> _datos;

    /// <summary>
    /// Inicializa una instancia del reporte de detalle de pagos grupales.
    /// </summary>
    /// <param name="titulo">Título del reporte</param>
    /// <param name="datos">Filas agrupadas y fila TOTAL</param>
    /// <param name="logo">Logo opcional del sponsor</param>
    /// <param name="fechaDesde">Fecha desde (opcional)</param>
    /// <param name="fechaHasta">Fecha hasta / corte</param>
    public ReporteDetallePagosGrupales(
        string titulo,
        List<ReporteDetallePagosGrupalesItemDto> datos,
        byte[]? logo = null,
        DateTime? fechaDesde = null,
        DateTime? fechaHasta = null)
    {
        Titulo = titulo ?? throw new ArgumentNullException(nameof(titulo));
        _datos = datos ?? throw new ArgumentNullException(nameof(datos));
        Logo = logo;
        FechaDesde = fechaDesde;
        FechaHasta = fechaHasta;
    }

    /// <inheritdoc />
    public object GetData() => _datos;
}
