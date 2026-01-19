using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar el Reporte de Alertas - Cancelaciones por Vendedor
/// </summary>
public class ConsultarAlertasCancelacionesVendedorCasoDeUso
{
    private readonly IAlertasRepositorio _repositorio;
    private readonly ILogger<ConsultarAlertasCancelacionesVendedorCasoDeUso> _logger;

    public ConsultarAlertasCancelacionesVendedorCasoDeUso(
        IAlertasRepositorio repositorio,
        ILogger<ConsultarAlertasCancelacionesVendedorCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la consulta de cancelaciones por vendedor
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<ReporteAlertasCancelacionesVendedorItemDto>> EjecutarAsync(
        ReporteAlertasCancelacionesVendedorConsultaRequest request,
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
                    "Consultando Alertas Cancelaciones por Vendedor: FechaDesde={FechaDesde}, FechaHasta={FechaHasta}, Paginado={Paginado}",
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
                _logger.LogError(ex, "Error al consultar Alertas Cancelaciones por Vendedor: {Mensaje}", ex.Message);
            }
            throw new InvalidOperationException("Error al consultar Alertas Cancelaciones por Vendedor", ex);
        }
    }

    private static void ValidarRequest(ReporteAlertasCancelacionesVendedorConsultaRequest request)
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

    private async Task<RespuestaConsultaRepositorio<ReporteAlertasCancelacionesVendedorItemDto>> EjecutarConsultaSegunPaginacion(
        ReporteAlertasCancelacionesVendedorConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken)
    {
        if (pagina.HasValue && tamanoPagina.HasValue)
        {
            var (datos, totalRegistros) = await _repositorio.ConsultarCancelacionesVendedorAsync(
                request, fechaDesde, fechaHasta, pagina.Value, tamanoPagina.Value, cancellationToken);

            return RespuestaConsultaRepositorio<ReporteAlertasCancelacionesVendedorItemDto>.ConPaginacion(
                datos, totalRegistros, pagina.Value, tamanoPagina.Value);
        }

        var exportRequest = new ReporteAlertasCancelacionesVendedorExportarRequest(
            FechaHasta: request.FechaHasta,
            FechaDesde: request.FechaDesde,  // Puede ser null
            Sponsors: request.Sponsors,
            GruposProducto: request.GruposProducto,
            Productos: request.Productos,
            Planes: request.Planes,
            Vendedores: request.Vendedores)
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };

        var datosCompletos = await _repositorio.ConsultarCancelacionesVendedorParaExportarAsync(
            exportRequest, fechaDesde, fechaHasta, cancellationToken);

        return RespuestaConsultaRepositorio<ReporteAlertasCancelacionesVendedorItemDto>.SinPaginacion(datosCompletos);
    }
}

