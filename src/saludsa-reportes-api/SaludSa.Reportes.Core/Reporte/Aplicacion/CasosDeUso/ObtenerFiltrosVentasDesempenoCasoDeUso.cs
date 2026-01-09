using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;

namespace Reportes.Aplicacion.CasosUso;

/// <summary>
/// Caso de uso para obtener los filtros disponibles para el Reporte de Ventas y Desempeño
/// </summary>
public class ObtenerFiltrosVentasDesempenoCasoDeUso
{
    private readonly IVentasDesempenoRepositorio _repositorio;
    private readonly ILogger<ObtenerFiltrosVentasDesempenoCasoDeUso> _logger;

    public ObtenerFiltrosVentasDesempenoCasoDeUso(
        IVentasDesempenoRepositorio repositorio,
        ILogger<ObtenerFiltrosVentasDesempenoCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<ReporteVentasDesempenoFiltrosDto> EjecutarAsync(CancellationToken cancellationToken = default)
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

