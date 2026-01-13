using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Entidades;

/// <summary>
/// Implementación de IReporte para Reporte de Cuotas Cobradas
/// </summary>
public class ReporteCuotasCobradas : IReporte
{
    public string Titulo { get; }
    public byte[]? Logo { get; }
    public DateTime? FechaDesde { get; }
    public DateTime? FechaHasta { get; }
    private readonly List<ReporteCuotasCobradasItemDto> _datos;

    public ReporteCuotasCobradas(
        string titulo,
        List<ReporteCuotasCobradasItemDto> datos,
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

    public object GetData() => _datos;
}

