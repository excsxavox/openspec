using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener filtros del Reporte de Cuotas Cobradas
/// </summary>
public class ObtenerFiltrosCuotasCobradasCasoDeUso
{
    private readonly ICuotasCobradasRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtenerFiltrosCuotasCobradasCasoDeUso(
        ICuotasCobradasRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene los filtros disponibles para el reporte
    /// </summary>
    public async Task<ReporteCuotasCobradasFiltrosDto> EjecutarAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var filtros = await _repositorio.ObtenerFiltrosAsync(cancellationToken);

            return filtros;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener filtros",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }
}

