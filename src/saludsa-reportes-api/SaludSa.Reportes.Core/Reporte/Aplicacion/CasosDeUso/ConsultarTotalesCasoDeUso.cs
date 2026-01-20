using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Validaciones;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar el Reporte Total con paginación
/// </summary>
public class ConsultarTotalesCasoDeUso
{
    private readonly ITotalRepositorio _totalRepositorio;
    private readonly ILogger<ConsultarTotalesCasoDeUso> _logger;

    public ConsultarTotalesCasoDeUso(
        ITotalRepositorio totalRepositorio,
        ILogger<ConsultarTotalesCasoDeUso> logger)
    {
        _totalRepositorio = totalRepositorio ?? throw new ArgumentNullException(nameof(totalRepositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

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

            // Validar fechas obligatorias
            if (string.IsNullOrWhiteSpace(request.FechaDesde))
            {
                throw new ArgumentException(MensajesValidacion.CampoFechaDesdeObligatorioYNoVacio, nameof(request));
            }

            if (string.IsNullOrWhiteSpace(request.FechaHasta))
            {
                throw new ArgumentException(MensajesValidacion.CampoFechaHastaObligatorioYNoVacio, nameof(request));
            }

            // Validar formato y rango de fechas
            var fechaDesde = Formato.StringToDateTime(request.FechaDesde) 
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.", nameof(request));
            var fechaHasta = Formato.StringToDateTime(request.FechaHasta) 
                ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.", nameof(request));

            // Validar que FechaDesde <= FechaHasta
            if (fechaDesde > fechaHasta)
            {
                throw new ArgumentException(
                    $"La fecha 'FechaDesde' ({request.FechaDesde}) debe ser menor o igual a 'FechaHasta' ({request.FechaHasta}).",
                    nameof(request));
            }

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

