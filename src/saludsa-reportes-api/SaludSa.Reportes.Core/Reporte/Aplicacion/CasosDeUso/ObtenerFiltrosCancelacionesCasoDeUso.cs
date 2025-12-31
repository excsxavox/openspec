using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;

namespace Reportes.Aplicacion.CasosUso;

/// <summary>
/// Caso de uso para obtener los filtros disponibles para el Reporte de Cancelaciones
/// </summary>
public class ObtenerFiltrosCancelacionesCasoDeUso
{
    private readonly ICancelacionRepositorio _repositorio;
    private readonly ILogger<ObtenerFiltrosCancelacionesCasoDeUso> _logger;

    public ObtenerFiltrosCancelacionesCasoDeUso(
        ICancelacionRepositorio repositorio,
        ILogger<ObtenerFiltrosCancelacionesCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<ReporteCancelacionesFiltrosDto> EjecutarAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var filtros = await _repositorio.ObtenerFiltrosAsync(cancellationToken);

            return filtros;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener filtros: {Mensaje}", ex.Message);
            throw;
        }
    }
}

