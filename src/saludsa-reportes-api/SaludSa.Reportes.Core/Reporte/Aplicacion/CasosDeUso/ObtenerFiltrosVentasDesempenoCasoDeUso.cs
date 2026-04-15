using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Aplicacion.CasosUso;

/// <summary>
/// Caso de uso para obtener los filtros disponibles para el Reporte de Ventas y Desempeño
/// </summary>
public class ObtenerFiltrosVentasDesempenoCasoDeUso
{
    private readonly IVentasDesempenoRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtenerFiltrosVentasDesempenoCasoDeUso(
        IVentasDesempenoRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<ReporteVentasDesempenoFiltrosDto> EjecutarAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var filtros = await _repositorio.ObtenerFiltrosAsync(cancellationToken);
            
            return filtros;
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ex is not ArgumentException)
        {
            const string mensaje = "Error al obtener filtros";
            _loggerEventGrid.Error(
                mensaje,
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw new ErrorOperacionException(mensaje, ex);
        }
    }
}

