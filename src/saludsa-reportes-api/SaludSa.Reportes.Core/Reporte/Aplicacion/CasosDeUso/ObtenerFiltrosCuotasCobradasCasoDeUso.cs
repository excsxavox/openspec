using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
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

