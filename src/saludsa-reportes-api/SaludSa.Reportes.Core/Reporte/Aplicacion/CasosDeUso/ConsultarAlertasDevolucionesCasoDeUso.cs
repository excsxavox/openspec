using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Validaciones;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar el Reporte de Alertas - Devoluciones
/// </summary>
public class ConsultarAlertasDevolucionesCasoDeUso
{
    private readonly IAlertasRepositorio _repositorio;
    private readonly ILogger<ConsultarAlertasDevolucionesCasoDeUso> _logger;

    public ConsultarAlertasDevolucionesCasoDeUso(
        IAlertasRepositorio repositorio,
        ILogger<ConsultarAlertasDevolucionesCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la consulta de devoluciones
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<ReporteAlertasDevolucionesItemDto>> EjecutarAsync(
        ReporteAlertasDevolucionesConsultaRequest request,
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
                    "Consultando Alertas Devoluciones: FechaDesde={FechaDesde}, FechaHasta={FechaHasta}, Paginado={Paginado}",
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
                _logger.LogError(ex, "Error al consultar Alertas Devoluciones: {Mensaje}", ex.Message);
            }
            throw new InvalidOperationException("Error al consultar Alertas Devoluciones", ex);
        }
    }

    private static void ValidarRequest(ReporteAlertasDevolucionesConsultaRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FechaDesde))
            throw new ArgumentException(MensajesValidacion.CampoFechaDesdeObligatorio, nameof(request));

        if (string.IsNullOrWhiteSpace(request.FechaHasta))
            throw new ArgumentException(MensajesValidacion.CampoFechaHastaObligatorio, nameof(request));
    }

    private static (DateTime fechaDesde, DateTime fechaHasta) ConvertirYValidarFechas(string fechaDesdeStr, string fechaHastaStr)
    {
        var fechaDesde = Formato.StringToDateTime(fechaDesdeStr)
            ?? throw new ArgumentException(string.Format(MensajesValidacion.FormatoCampoFechaInvalido, "FechaDesde"));
        var fechaHasta = Formato.StringToDateTime(fechaHastaStr)
            ?? throw new ArgumentException(string.Format(MensajesValidacion.FormatoCampoFechaInvalido, "FechaHasta"));

        if (fechaDesde > fechaHasta)
        {
            throw new ArgumentException(
                $"La fecha 'Desde' ({fechaDesdeStr}) no puede ser mayor que 'Hasta' ({fechaHastaStr})");
        }

        return (fechaDesde, fechaHasta);
    }

    private async Task<RespuestaConsultaRepositorio<ReporteAlertasDevolucionesItemDto>> EjecutarConsultaSegunPaginacion(
        ReporteAlertasDevolucionesConsultaRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken)
    {
        if (pagina.HasValue && tamanoPagina.HasValue)
        {
            var (datos, totalRegistros) = await _repositorio.ConsultarDevolucionesAsync(
                request, fechaDesde, fechaHasta, pagina.Value, tamanoPagina.Value, cancellationToken);

            return RespuestaConsultaRepositorio<ReporteAlertasDevolucionesItemDto>.ConPaginacion(
                datos, totalRegistros, pagina.Value, tamanoPagina.Value);
        }

        var exportRequest = new ReporteAlertasDevolucionesExportarRequest(
            TipoReporte: request.TipoReporte,
            request.FechaDesde,
            request.FechaHasta,
            request.Sponsors,
            request.GruposProducto,
            request.Productos,
            request.Planes)
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };

        var datosCompletos = await _repositorio.ConsultarDevolucionesParaExportarAsync(
            exportRequest, fechaDesde, fechaHasta, cancellationToken);

        return RespuestaConsultaRepositorio<ReporteAlertasDevolucionesItemDto>.SinPaginacion(datosCompletos);
    }
}

