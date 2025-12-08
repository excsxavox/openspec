using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;

namespace Reportes.Aplicacion.CasosUso;

/// <summary>
/// Caso de uso para obtener los filtros disponibles para el Reporte de Ventas
/// </summary>
public class ObtenerFiltrosVentasCasoDeUso
{
    private readonly IVentaRepositorio _repositorio;
    private readonly ILogger<ObtenerFiltrosVentasCasoDeUso> _logger;

    public ObtenerFiltrosVentasCasoDeUso(
        IVentaRepositorio repositorio,
        ILogger<ObtenerFiltrosVentasCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<ReporteVentasFiltrosDto> EjecutarAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Ejecutando caso de uso: ObtenerFiltrosVentas");
        
        try
        {
            var filtros = await _repositorio.ObtenerFiltrosAsync(cancellationToken);
            
            _logger.LogInformation(
                "Filtros obtenidos - Sponsors: {Sponsors}, TiposProducto: {TiposProducto}, Productos: {Productos}",
                filtros.Sponsors.Count, filtros.TiposProducto.Count, filtros.Productos.Count);
            
            return filtros;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener filtros: {Mensaje}", ex.Message);
            throw;
        }
    }
}

