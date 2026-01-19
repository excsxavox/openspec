using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Aplicacion.CasosUso;

/// <summary>
/// Caso de uso para consultar movimientos de agencias con filtros (con o sin paginación).
/// Unifica la lógica en un solo método que determina automáticamente el tipo de respuesta.
/// </summary>
public class ConsultarMovimientoAgenciasCasoDeUso
{
    private readonly IMovimientoAgenciasRepositorio _repositorio;
    private readonly ILogger<ConsultarMovimientoAgenciasCasoDeUso> _logger;

    public ConsultarMovimientoAgenciasCasoDeUso(
        IMovimientoAgenciasRepositorio repositorio,
        ILogger<ConsultarMovimientoAgenciasCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la consulta de movimientos de agencias. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// </summary>
    /// <param name="request">Filtros de la consulta</param>
    /// <param name="pagina">Página solicitada (opcional, null si no hay paginación)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional, null si no hay paginación)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>RespuestaConsultaRepositorio que encapsula todos los datos necesarios para construir la respuesta API</returns>
    /// <exception cref="ArgumentException">Si las fechas son inválidas o están fuera de rango</exception>
    public async Task<RespuestaConsultaRepositorio<ReporteMovimientoAgenciasItemDto>> EjecutarAsync(
        ReporteMovimientoAgenciasConsultaRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        // Validar FechaHasta (obligatoria)
        if (string.IsNullOrWhiteSpace(request.FechaHasta))
        {
            throw new ArgumentException(MensajesValidacion.CampoFechaHastaObligatorioYNoVacio, nameof(request));
        }

        // Validar que al menos un sponsor esté presente
        if (request.Sponsors == null || request.Sponsors.Count == 0)
        {
            throw new ArgumentException("El campo 'Sponsors' es obligatorio y debe contener al menos un valor.", nameof(request));
        }

        // Convertir strings a DateTime (valida formato, rango y fechas inválidas)
        DateTime? fechaDesde = null;
        DateTime fechaHasta;

        // Convertir FechaDesde solo si viene (es opcional)
        if (!string.IsNullOrWhiteSpace(request.FechaDesde))
        {
            try
            {
                var fechaDesdeNullable = Formato.StringToDateTime(request.FechaDesde);
                if (!fechaDesdeNullable.HasValue)
                {
                    throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.", nameof(request));
                }
                fechaDesde = fechaDesdeNullable.Value;
            }
            catch (ArgumentException ex)
            {
                throw new ArgumentException($"Error en el campo 'FechaDesde': {ex.Message}", nameof(request), ex);
            }
        }

        try
        {
            var fechaHastaNullable = Formato.StringToDateTime(request.FechaHasta);
            if (!fechaHastaNullable.HasValue)
            {
                throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.", nameof(request));
            }
            fechaHasta = fechaHastaNullable.Value;
        }
        catch (ArgumentException ex)
        {
            throw new ArgumentException($"Error en el campo 'FechaHasta': {ex.Message}", nameof(request), ex);
        }

        // Validar lógica de negocio: Si FechaDesde viene, no puede ser mayor que FechaHasta
        if (fechaDesde.HasValue && fechaDesde.Value > fechaHasta)
        {
            throw new ArgumentException(
                $"La fecha 'Desde' ({request.FechaDesde}) no puede ser mayor que la fecha 'Hasta' ({request.FechaHasta}).",
                nameof(request));
        }

        try
        {
            RespuestaConsultaRepositorio<ReporteMovimientoAgenciasItemDto> respuestaRepositorio;

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                var (datos, totalRegistros) = await _repositorio.ConsultarMovimientoAgenciasAsync(
                    request,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                respuestaRepositorio = RespuestaConsultaRepositorio<ReporteMovimientoAgenciasItemDto>.ConPaginacion(
                    datos: datos,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value
                );
            }
            else
            {
                var requestExportar = new ReporteMovimientoAgenciasExportarRequest(
                    FechaHasta: request.FechaHasta,
                    Sponsors: request.Sponsors,
                    FechaDesde: request.FechaDesde,  // Puede ser null
                    Perfiles: request.Perfiles,
                    NombreUsuario: request.NombreUsuario
                )
                {
                    FiltrosDinamicos = request.FiltrosDinamicos
                };

                var datos = await _repositorio.ConsultarMovimientoAgenciasParaExportarAsync(
                    requestExportar,
                    cancellationToken
                );

                respuestaRepositorio = RespuestaConsultaRepositorio<ReporteMovimientoAgenciasItemDto>.SinPaginacion(datos);
            }

            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar movimientos de agencias. FechaDesde: {FechaDesde}, FechaHasta: {FechaHasta}, Sponsors: {Sponsors}", 
                request.FechaDesde, request.FechaHasta, string.Join(", ", request.Sponsors ?? new List<string>()));
            throw new InvalidOperationException($"Error al consultar movimientos de agencias. FechaDesde: {request.FechaDesde}, FechaHasta: {request.FechaHasta}", ex);
        }
    }
}
