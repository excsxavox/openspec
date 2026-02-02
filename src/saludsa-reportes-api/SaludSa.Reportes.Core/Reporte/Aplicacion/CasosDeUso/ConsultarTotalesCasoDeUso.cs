using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Aplicacion.Validaciones;
using Reportes.Dominio.Repositorios;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar el Reporte Total con paginación
/// </summary>
public class ConsultarTotalesCasoDeUso
{
    private readonly ITotalRepositorio _totalRepositorio;
    private readonly ILogger<ConsultarTotalesCasoDeUso> _logger;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio de totales y el logger.
    /// </summary>
    public ConsultarTotalesCasoDeUso(
        ITotalRepositorio totalRepositorio,
        ILogger<ConsultarTotalesCasoDeUso> logger)
    {
        _totalRepositorio = totalRepositorio ?? throw new ArgumentNullException(nameof(totalRepositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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
            _logger.LogInformation(
                "Consultando Reporte Total - Página: {Pagina}, Tamaño: {TamanoPagina}",
                pagina, tamanoPagina);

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

            _logger.LogInformation(
                "Consulta completada - Total registros: {TotalRegistros}, Página: {Pagina}/{TotalPaginas}",
                totalRegistros, pagina, totalPaginas);

            return new ReporteTotalConsultaResponse(datos, paginacion);
        }
        catch (ArgumentException)
        {
            throw; // Re-lanzar excepciones de validación sin modificar
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar Reporte Total");
            throw new InvalidOperationException($"Error al consultar Reporte Total. FechaDesde: {request?.FechaDesde}, FechaHasta: {request?.FechaHasta}, Página: {pagina}, TamañoPágina: {tamanoPagina}. Ver excepción interna para más detalles.", ex);
        }
    }
}

