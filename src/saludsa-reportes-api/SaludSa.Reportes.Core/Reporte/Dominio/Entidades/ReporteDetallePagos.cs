using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Entidades;

/// <summary>
/// Implementación de IReporte para el Reporte de Detalle de Pagos.
/// </summary>
public class ReporteDetallePagos : IReporte
{
    /// <inheritdoc />
    public string Titulo { get; }

    /// <inheritdoc />
    public byte[]? Logo { get; }

    /// <summary>
    /// Fecha desde del período del reporte.
    /// </summary>
    public DateTime? FechaDesde { get; }

    /// <summary>
    /// Fecha hasta del período del reporte.
    /// </summary>
    public DateTime? FechaHasta { get; }

    private readonly List<ReporteDetallePagosItemDto> _datos;

    /// <summary>
    /// Inicializa una nueva instancia del reporte de detalle de pagos.
    /// </summary>
    /// <param name="titulo">Título del reporte</param>
    /// <param name="datos">Lista de ítems del reporte</param>
    /// <param name="logo">Logo opcional</param>
    /// <param name="fechaDesde">Fecha desde del período</param>
    /// <param name="fechaHasta">Fecha hasta del período</param>
    public ReporteDetallePagos(
        string titulo,
        List<ReporteDetallePagosItemDto> datos,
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
