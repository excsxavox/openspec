using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Aplicacion.Validaciones;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar el Reporte Total con paginación
/// </summary>
public class ConsultarTotalesCasoDeUso
{
    private readonly ITotalRepositorio _totalRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio de totales y el logger.
    /// </summary>
    public ConsultarTotalesCasoDeUso(
        ITotalRepositorio totalRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _totalRepositorio = totalRepositorio ?? throw new ArgumentNullException(nameof(totalRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta del reporte total con los filtros y paginación indicados.
    /// </summary>
    /// <param name="request">Criterios de la consulta (fechas, tipo fecha, zonificación, etc.)</param>
    /// <param name="pagina">Página solicitada (base 1)</param>
    /// <param name="tamanoPagina">Cantidad de registros por página</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con datos y paginación</returns>
    public async Task<ReporteTotalConsultaResponse> EjecutarAsync(
        ReporteTotalConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validar y convertir fechas usando helper compartido (solo para validación)
            FechaHelper.ValidarFechaHastaObligatoria(request.FechaHasta, nameof(request));
            (_, _) = FechaHelper.ConvertirYValidarFechas(request.FechaDesde, request.FechaHasta);

            // Consultar datos
            var (datos, totalRegistros) = await _totalRepositorio.ConsultarTotalesAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            // Calcular total de páginas
            var totalPaginas = (int)Math.Ceiling(totalRegistros / (double)tamanoPagina);

            var paginacion = new PaginacionDto(
                TotalRegistros: totalRegistros,
                PaginaActual: pagina,
                TamanoPagina: tamanoPagina,
                TotalPaginas: totalPaginas
            );

            return new ReporteTotalConsultaResponse(datos, paginacion);
        }
        catch (ArgumentException)
        {
            throw; // Re-lanzar excepciones de validación sin modificar
        }
        catch (Exception ex)
        {
            var propsError = new Dictionary<string, string>
            {
                { "FechaDesde", request?.FechaDesde ?? "null" },
                { "FechaHasta", request?.FechaHasta ?? "null" },
                { "TipoFecha", request?.TipoFecha.ToString() ?? "null" },
                { "Pagina", pagina.ToString() },
                { "TamanoPagina", tamanoPagina.ToString() },
                { "Productos", request?.Productos != null ? string.Join(",", request.Productos) : "null" },
                { "Planes", request?.Planes != null ? string.Join(",", request.Planes) : "null" },
                { "Sponsors", request?.Sponsors != null ? string.Join(",", request.Sponsors) : "null" },
                { "Vendedores", request?.Vendedores != null ? string.Join(",", request.Vendedores) : "null" },
                { "Mensaje", ex.Message },
                { "InnerException", ex.InnerException?.Message ?? "null" }
            };
            _loggerEventGrid.Error("Error al consultar Reporte Total - ConsultarTotalesCasoDeUso", ex, propsError);
            throw new InvalidOperationException($"Error al consultar Reporte Total. FechaDesde: {request?.FechaDesde}, FechaHasta: {request?.FechaHasta}, Página: {pagina}, TamañoPágina: {tamanoPagina}. Ver excepción interna para más detalles.", ex);
        }
    }
}

