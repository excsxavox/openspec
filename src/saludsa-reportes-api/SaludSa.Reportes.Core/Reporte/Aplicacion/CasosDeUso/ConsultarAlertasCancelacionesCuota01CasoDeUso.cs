using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar el Reporte de Alertas - Cancelaciones Cuota 0 y 1
/// </summary>
public class ConsultarAlertasCancelacionesCuota01CasoDeUso
{
    private readonly IAlertasRepositorio _repositorio;
    private readonly ILogger<ConsultarAlertasCancelacionesCuota01CasoDeUso> _logger;

    public ConsultarAlertasCancelacionesCuota01CasoDeUso(
        IAlertasRepositorio repositorio,
        ILogger<ConsultarAlertasCancelacionesCuota01CasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la consulta de cancelaciones cuota 0 y 1
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<ReporteAlertasCancelacionesCuota01ItemDto>> EjecutarAsync(
        ReporteAlertasCancelacionesCuota01ConsultaRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        ValidarRequest(request);
        var (fechaDesde, fechaHasta) = ConvertirYValidarFechas(request.FechaDesde, request.FechaHasta);

        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Consultando Alertas Cancelaciones Cuota 0-1: FechaDesde={FechaDesde}, FechaHasta={FechaHasta}, Paginado={Paginado}",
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
                _logger.LogError(ex, "Error al consultar Alertas Cancelaciones Cuota 0-1: {Mensaje}", ex.Message);
            }
            throw new InvalidOperationException("Error al consultar Alertas Cancelaciones Cuota 0-1", ex);
        }
    }

    private static void ValidarRequest(ReporteAlertasCancelacionesCuota01ConsultaRequest request)
    {
        // FechaDesde es opcional, solo validar FechaHasta
        if (string.IsNullOrWhiteSpace(request.FechaHasta))
            throw new ArgumentException(MensajesValidacion.CampoFechaHastaObligatorio, nameof(request));
    }

    private static (DateTime? fechaDesde, DateTime fechaHasta) ConvertirYValidarFechas(string? fechaDesdeStr, string fechaHastaStr)
    {
        DateTime? fechaDesde = null;
        if (!string.IsNullOrWhiteSpace(fechaDesdeStr))
        {
            fechaDesde = Formato.StringToDateTime(fechaDesdeStr)
                ?? throw new ArgumentException(string.Format(MensajesValidacion.FormatoCampoFechaInvalido, "FechaDesde"));
        }

        var fechaHasta = Formato.StringToDateTime(fechaHastaStr)
            ?? throw new ArgumentException(string.Format(MensajesValidacion.FormatoCampoFechaInvalido, "FechaHasta"));

        if (fechaDesde.HasValue && fechaDesde.Value > fechaHasta)
        {
            throw new ArgumentException(
                $"La fecha 'Desde' ({fechaDesdeStr}) no puede ser mayor que 'Hasta' ({fechaHastaStr})");
        }

        return (fechaDesde, fechaHasta);
    }

    private async Task<RespuestaConsultaRepositorio<ReporteAlertasCancelacionesCuota01ItemDto>> EjecutarConsultaSegunPaginacion(
        ReporteAlertasCancelacionesCuota01ConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken)
    {
        if (pagina.HasValue && tamanoPagina.HasValue)
        {
            var (datos, totalRegistros) = await _repositorio.ConsultarCancelacionesCuota01Async(
                request, fechaDesde, fechaHasta, pagina.Value, tamanoPagina.Value, cancellationToken);

            return RespuestaConsultaRepositorio<ReporteAlertasCancelacionesCuota01ItemDto>.ConPaginacion(
                datos, totalRegistros, pagina.Value, tamanoPagina.Value);
        }

        var exportRequest = new ReporteAlertasCancelacionesCuota01ExportarRequest(
            FechaHasta: request.FechaHasta,
            FechaDesde: request.FechaDesde,  // Puede ser null
            Sponsors: request.Sponsors,
            GruposProducto: request.GruposProducto,
            Productos: request.Productos,
            Planes: request.Planes)
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };

        var datosCompletos = await _repositorio.ConsultarCancelacionesCuota01ParaExportarAsync(
            exportRequest, fechaDesde, fechaHasta, cancellationToken);

        return RespuestaConsultaRepositorio<ReporteAlertasCancelacionesCuota01ItemDto>.SinPaginacion(datosCompletos);
    }
}

