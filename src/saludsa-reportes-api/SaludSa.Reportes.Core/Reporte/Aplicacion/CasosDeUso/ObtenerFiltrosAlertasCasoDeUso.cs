using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener los filtros disponibles del Reporte de Alertas
/// </summary>
public class ObtenerFiltrosAlertasCasoDeUso
{
    private readonly IAlertasRepositorio _repositorio;
    private readonly ILogger<ObtenerFiltrosAlertasCasoDeUso> _logger;

    public ObtenerFiltrosAlertasCasoDeUso(
        IAlertasRepositorio repositorio,
        ILogger<ObtenerFiltrosAlertasCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la obtención de filtros disponibles para el Reporte de Alertas
    /// </summary>
    public async Task<ReporteAlertasFiltrosDto> EjecutarAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Obteniendo filtros para Reporte de Alertas");
            }

            var filtros = await _repositorio.ObtenerFiltrosAsync(cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Filtros obtenidos: {Sponsors} sponsors, {GruposProducto} grupos, {Productos} productos, {Planes} planes, {Vendedores} vendedores",
                    filtros.Sponsors.Count,
                    filtros.GruposProducto.Count,
                    filtros.Productos.Count,
                    filtros.Planes.Count,
                    filtros.Vendedores.Count);
            }

            return filtros;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener filtros de Alertas: {Mensaje}", ex.Message);
            }
            throw new InvalidOperationException("Error al obtener filtros de Alertas", ex);
        }
    }
}

