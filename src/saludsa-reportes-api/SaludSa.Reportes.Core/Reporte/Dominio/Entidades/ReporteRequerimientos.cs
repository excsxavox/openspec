using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Entidades;

/// <summary>
/// Implementación de IReporte para Reporte de Requerimientos
/// </summary>
public class ReporteRequerimientos : IReporte
{
    public string Titulo { get; }
    public byte[]? Logo { get; }
    public DateTime? FechaDesde { get; }
    public DateTime? FechaHasta { get; }
    private readonly List<ReporteRequerimientosItemDto> _datos;

    /// <summary>
    /// Inicializa una instancia del reporte de requerimientos.
    /// </summary>
    /// <param name="titulo">Título del reporte.</param>
    /// <param name="datos">Lista de items del reporte de requerimientos.</param>
    /// <param name="logo">Logo opcional del reporte.</param>
    /// <param name="fechaDesde">Fecha desde opcional.</param>
    /// <param name="fechaHasta">Fecha hasta opcional.</param>
    public ReporteRequerimientos(
        string titulo,
        List<ReporteRequerimientosItemDto> datos,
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
