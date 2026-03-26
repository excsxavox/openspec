using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Entidades;

/// <summary>
/// Implementación de IReporte para el Reporte de Liquidación Mensual por Producto.
/// </summary>
public class ReporteLiquidacionMensualProducto : IReporte
{
    /// <inheritdoc />
    public string Titulo { get; }

    /// <inheritdoc />
    public byte[]? Logo { get; }

    /// <inheritdoc />
    public DateTime? FechaDesde { get; }

    /// <inheritdoc />
    public DateTime? FechaHasta { get; }

    private readonly List<ReporteLiquidacionMensualProductoItemDto> _datos;

    /// <summary>
    /// Inicializa el reporte con título, datos y opcionales logo y fechas.
    /// </summary>
    public ReporteLiquidacionMensualProducto(
        string titulo,
        List<ReporteLiquidacionMensualProductoItemDto> datos,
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
