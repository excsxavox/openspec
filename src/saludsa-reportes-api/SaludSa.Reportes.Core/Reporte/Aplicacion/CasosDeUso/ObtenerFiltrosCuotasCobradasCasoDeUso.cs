using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener filtros del Reporte de Cuotas Cobradas
/// </summary>
public class ObtenerFiltrosCuotasCobradasCasoDeUso
{
    private readonly ICuotasCobradasRepositorio _repositorio;
    private readonly ILogger<ObtenerFiltrosCuotasCobradasCasoDeUso> _logger;

    public ObtenerFiltrosCuotasCobradasCasoDeUso(
        ICuotasCobradasRepositorio repositorio,
        ILogger<ObtenerFiltrosCuotasCobradasCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Obtiene los filtros disponibles para el reporte
    /// </summary>
    public async Task<ReporteCuotasCobradasFiltrosDto> EjecutarAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Obteniendo filtros para Reporte de Cuotas Cobradas");

            var filtros = await _repositorio.ObtenerFiltrosAsync(cancellationToken);

            _logger.LogInformation(
                "Filtros obtenidos correctamente: {TotalSponsors} sponsors, {TotalGrupos} grupos, {TotalProductos} productos",
                filtros.Sponsors.Count, filtros.GruposProducto.Count, filtros.Productos.Count);

            return filtros;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener filtros: {Mensaje}", ex.Message);
            throw;
        }
    }
}

