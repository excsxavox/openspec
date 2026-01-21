using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Aplicacion.Validaciones;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar el Reporte de Alertas - Re-ventas
/// </summary>
public class ConsultarAlertasReventasCasoDeUso
{
    private readonly IAlertasRepositorio _repositorio;
    private readonly ILogger<ConsultarAlertasReventasCasoDeUso> _logger;

    public ConsultarAlertasReventasCasoDeUso(
        IAlertasRepositorio repositorio,
        ILogger<ConsultarAlertasReventasCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la consulta de re-ventas
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<ReporteAlertasReventasItemDto>> EjecutarAsync(
        ReporteAlertasReventasConsultaRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        ValidarRequest(request);
        var (fechaDesde, fechaHasta) = FechaHelper.ConvertirYValidarFechas(request.FechaDesde, request.FechaHasta);

        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Consultando Alertas Re-ventas: FechaDesde={FechaDesde}, FechaHasta={FechaHasta}, Paginado={Paginado}",
                    request.FechaDesde, request.FechaHasta, pagina.HasValue);
            }

            var respuesta = await EjecutarConsultaSegunPaginacion(
                request, fechaDesde, fechaHasta, pagina, tamanoPagina, cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Consulta completada: {TotalRegistros} registros encontrados",
                    respuesta.TotalRegistros);
            }

            return respuesta;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al consultar Alertas Re-ventas: {Mensaje}", ex.Message);
            }
            throw new InvalidOperationException("Error al consultar Alertas Re-ventas", ex);
        }
    }

    private static void ValidarRequest(ReporteAlertasReventasConsultaRequest request)
    {
        FechaHelper.ValidarFechaHastaObligatoria(request.FechaHasta, nameof(request));
    }

    private async Task<RespuestaConsultaRepositorio<ReporteAlertasReventasItemDto>> EjecutarConsultaSegunPaginacion(
        ReporteAlertasReventasConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken)
    {
        if (pagina.HasValue && tamanoPagina.HasValue)
        {
            var (datos, totalRegistros) = await _repositorio.ConsultarReventasAsync(
                request, fechaDesde, fechaHasta, pagina.Value, tamanoPagina.Value, cancellationToken);

            return RespuestaConsultaRepositorio<ReporteAlertasReventasItemDto>.ConPaginacion(
                datos, totalRegistros, pagina.Value, tamanoPagina.Value);
        }

        if (request.FechaHasta == null)
        {
            throw new ArgumentException("El request debe tener todos los campos requeridos especificados", nameof(request));
        }

        var exportRequest = new ReporteAlertasReventasExportarRequest(
            TipoReporte: request.TipoReporte,
            request.FechaHasta,
            request.FechaDesde,
            request.Sponsors,
            request.GruposProducto,
            request.Productos,
            request.Planes)
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };

        var datosCompletos = await _repositorio.ConsultarReventasParaExportarAsync(
            exportRequest, fechaDesde, fechaHasta, cancellationToken);

        return RespuestaConsultaRepositorio<ReporteAlertasReventasItemDto>.SinPaginacion(datosCompletos);
    }
}

