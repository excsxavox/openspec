using Reportes.Aplicacion.DTOs;

namespace Reportes.Dominio.Entidades;

/// <summary>
/// Reporte de Alertas - Re-ventas
/// </summary>
public class ReporteAlertasReventas : IReporte
{
    public string Titulo { get; }
    public byte[]? Logo { get; }
    public DateTime? FechaDesde { get; }
    public DateTime? FechaHasta { get; }
    private readonly List<ReporteAlertasReventasItemDto> _datos;

    public ReporteAlertasReventas(
        string titulo,
        List<ReporteAlertasReventasItemDto> datos,
        byte[]? logo = null,
        DateTime? fechaDesde = null,
        DateTime? fechaHasta = null)
    {
        Titulo = titulo ?? "REPORTE DE ALERTAS - RE-VENTAS";
        _datos = datos ?? new List<ReporteAlertasReventasItemDto>();
        Logo = logo;
        FechaDesde = fechaDesde;
        FechaHasta = fechaHasta;
    }

    public object GetData() => _datos;
}

/// <summary>
/// Reporte de Alertas - Cancelaciones Cuota 0 y 1
/// </summary>
public class ReporteAlertasCancelacionesCuota01 : IReporte
{
    public string Titulo { get; }
    public byte[]? Logo { get; }
    public DateTime? FechaDesde { get; }
    public DateTime? FechaHasta { get; }
    private readonly List<ReporteAlertasCancelacionesCuota01ItemDto> _datos;

    public ReporteAlertasCancelacionesCuota01(
        string titulo,
        List<ReporteAlertasCancelacionesCuota01ItemDto> datos,
        byte[]? logo = null,
        DateTime? fechaDesde = null,
        DateTime? fechaHasta = null)
    {
        Titulo = titulo ?? "REPORTE DE ALERTAS - CANCELACIONES CUOTA 0 Y 1";
        _datos = datos ?? new List<ReporteAlertasCancelacionesCuota01ItemDto>();
        Logo = logo;
        FechaDesde = fechaDesde;
        FechaHasta = fechaHasta;
    }

    public object GetData() => _datos;
}

/// <summary>
/// Reporte de Alertas - Cancelaciones por Vendedor
/// </summary>
public class ReporteAlertasCancelacionesVendedor : IReporte
{
    public string Titulo { get; }
    public byte[]? Logo { get; }
    public DateTime? FechaDesde { get; }
    public DateTime? FechaHasta { get; }
    private readonly List<ReporteAlertasCancelacionesVendedorItemDto> _datos;

    public ReporteAlertasCancelacionesVendedor(
        string titulo,
        List<ReporteAlertasCancelacionesVendedorItemDto> datos,
        byte[]? logo = null,
        DateTime? fechaDesde = null,
        DateTime? fechaHasta = null)
    {
        Titulo = titulo ?? "REPORTE DE ALERTAS - CANCELACIONES POR VENDEDOR";
        _datos = datos ?? new List<ReporteAlertasCancelacionesVendedorItemDto>();
        Logo = logo;
        FechaDesde = fechaDesde;
        FechaHasta = fechaHasta;
    }

    public object GetData() => _datos;
}

/// <summary>
/// Reporte de Alertas - Devoluciones
/// </summary>
public class ReporteAlertasDevoluciones : IReporte
{
    public string Titulo { get; }
    public byte[]? Logo { get; }
    public DateTime? FechaDesde { get; }
    public DateTime? FechaHasta { get; }
    private readonly List<ReporteAlertasDevolucionesItemDto> _datos;

    public ReporteAlertasDevoluciones(
        string titulo,
        List<ReporteAlertasDevolucionesItemDto> datos,
        byte[]? logo = null,
        DateTime? fechaDesde = null,
        DateTime? fechaHasta = null)
    {
        Titulo = titulo ?? "REPORTE DE ALERTAS - DEVOLUCIONES";
        _datos = datos ?? new List<ReporteAlertasDevolucionesItemDto>();
        Logo = logo;
        FechaDesde = fechaDesde;
        FechaHasta = fechaHasta;
    }

    public object GetData() => _datos;
}
