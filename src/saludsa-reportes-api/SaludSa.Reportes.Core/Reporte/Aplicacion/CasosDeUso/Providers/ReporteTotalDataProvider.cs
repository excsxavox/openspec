using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using Reportes.Dominio.Repositorios;

namespace Reportes.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Provider de datos para Reporte Total
/// </summary>
public class ReporteTotalDataProvider : IReporteDataProvider<ReporteTotalExportarRequest, ReporteTotalItemDto>
{
    private readonly ITotalRepositorio _totalRepositorio;

    public string NombreReporte => "REPORTE TOTAL";

    public ReporteTotalDataProvider(ITotalRepositorio totalRepositorio)
    {
        _totalRepositorio = totalRepositorio ?? throw new ArgumentNullException(nameof(totalRepositorio));
    }

    public async Task<List<ReporteTotalItemDto>> ObtenerDatosAsync(
        ReporteTotalExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        return await _totalRepositorio.ConsultarTotalesParaExportarAsync(request, cancellationToken);
    }
}

