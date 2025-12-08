using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;

namespace Reportes.Aplicacion.CasosUso;

/// <summary>
/// Caso de uso para consultar ventas con filtros y paginación
/// </summary>
public class ConsultarVentasCasoDeUso
{
    private readonly IVentaRepositorio _repositorio;
    private readonly ILogger<ConsultarVentasCasoDeUso> _logger;

    public ConsultarVentasCasoDeUso(
        IVentaRepositorio repositorio,
        ILogger<ConsultarVentasCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<ReporteVentasConsultaResponse> EjecutarAsync(
        ReporteVentasConsultaRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Ejecutando caso de uso: ConsultarVentas - Página: {Pagina}, Tamaño: {TamanoPagina}",
            request.Pagina, request.TamanoPagina);

        // Validaciones
        if (request.Pagina < 1)
        {
            throw new ArgumentException("La página debe ser mayor a 0", nameof(request));
        }

        if (request.TamanoPagina < 1 || request.TamanoPagina > 100)
        {
            throw new ArgumentException("El tamaño de página debe estar entre 1 y 100", nameof(request));
        }

        if (request.FechaDesde.HasValue && request.FechaHasta.HasValue && 
            request.FechaDesde > request.FechaHasta)
        {
            throw new ArgumentException("La fecha Desde no puede ser mayor que la fecha Hasta", nameof(request));
        }

        try
        {
            var (datos, totalRegistros) = await _repositorio.ConsultarVentasAsync(request, cancellationToken);
            
            var totalPaginas = (int)Math.Ceiling(totalRegistros / (double)request.TamanoPagina);

            _logger.LogInformation(
                "Consulta completada - Total registros: {Total}, Página: {Pagina}, Total páginas: {TotalPaginas}",
                totalRegistros, request.Pagina, totalPaginas);

            return new ReporteVentasConsultaResponse(
                Datos: datos,
                TotalRegistros: totalRegistros,
                PaginaActual: request.Pagina,
                TamanoPagina: request.TamanoPagina,
                TotalPaginas: totalPaginas
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar ventas: {Mensaje}", ex.Message);
            throw;
        }
    }
}

