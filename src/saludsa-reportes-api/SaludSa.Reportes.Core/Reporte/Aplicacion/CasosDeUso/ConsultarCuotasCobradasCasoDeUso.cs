using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar el Reporte de Cuotas Cobradas
/// Respeta las reglas de complejidad ciclomática (max 10) y cognitiva (max 15)
/// </summary>
public class ConsultarCuotasCobradasCasoDeUso
{
    private readonly ICuotasCobradasRepositorio _repositorio;
    private readonly ILogger<ConsultarCuotasCobradasCasoDeUso> _logger;

    public ConsultarCuotasCobradasCasoDeUso(
        ICuotasCobradasRepositorio repositorio,
        ILogger<ConsultarCuotasCobradasCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la consulta de cuotas cobradas. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<ReporteCuotasCobradasItemDto>> EjecutarAsync(
        ReporteCuotasCobradasConsultaRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        // Validaciones separadas en métodos privados (reduce complejidad)
        ValidarRequest(request);
        var (fechaDesde, fechaHasta) = ConvertirYValidarFechas(request);

        try
        {
            _logger.LogInformation(
                "Consultando Cuotas Cobradas: FechaDesde={FechaDesde}, FechaHasta={FechaHasta}, Paginado={Paginado}",
                request.FechaDesde, request.FechaHasta, pagina.HasValue);

            var respuesta = await EjecutarConsultaSegunPaginacion(
                request, fechaDesde, fechaHasta, pagina, tamanoPagina, cancellationToken);

            _logger.LogInformation(
                "Consulta completada: {TotalRegistros} registros encontrados",
                respuesta.TotalRegistros);

            return respuesta;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar Cuotas Cobradas: {Mensaje}", ex.Message);
            throw;
        }
    }

    // Métodos privados para reducir complejidad ciclomática

    private void ValidarRequest(ReporteCuotasCobradasConsultaRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FechaDesde))
            throw new ArgumentException(MensajesValidacion.CampoFechaDesdeObligatorio, nameof(request));

        if (string.IsNullOrWhiteSpace(request.FechaHasta))
            throw new ArgumentException(MensajesValidacion.CampoFechaHastaObligatorio, nameof(request));
    }

    private (DateTime fechaDesde, DateTime fechaHasta) ConvertirYValidarFechas(
        ReporteCuotasCobradasConsultaRequest request)
    {
        var fechaDesde = ConvertirFecha(request.FechaDesde, "FechaDesde");
        var fechaHasta = ConvertirFecha(request.FechaHasta, "FechaHasta");

        if (fechaDesde > fechaHasta)
        {
            throw new ArgumentException(
                $"La fecha 'Desde' ({request.FechaDesde}) no puede ser mayor que 'Hasta' ({request.FechaHasta})");
        }

        return (fechaDesde, fechaHasta);
    }

    private DateTime ConvertirFecha(string fecha, string nombreCampo)
    {
        try
        {
            var fechaConvertida = Formato.StringToDateTime(fecha);

            if (!fechaConvertida.HasValue)
                throw new ArgumentException(string.Format(MensajesValidacion.FormatoCampoFechaInvalido, nombreCampo));

            return fechaConvertida.Value;
        }
        catch (ArgumentException ex)
        {
            throw new ArgumentException($"Error en el campo '{nombreCampo}': {ex.Message}", nombreCampo, ex);
        }
    }

    private async Task<RespuestaConsultaRepositorio<ReporteCuotasCobradasItemDto>> EjecutarConsultaSegunPaginacion(
        ReporteCuotasCobradasConsultaRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken)
    {
        if (pagina.HasValue && tamanoPagina.HasValue)
        {
            return await ConsultarConPaginacion(
                request, fechaDesde, fechaHasta, pagina.Value, tamanoPagina.Value, cancellationToken);
        }

        return await ConsultarSinPaginacion(request, fechaDesde, fechaHasta, cancellationToken);
    }

    private async Task<RespuestaConsultaRepositorio<ReporteCuotasCobradasItemDto>> ConsultarConPaginacion(
        ReporteCuotasCobradasConsultaRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken)
    {
        var (datos, totalRegistros) = await _repositorio.ConsultarCuotasCobradasAsync(
            request, fechaDesde, fechaHasta, pagina, tamanoPagina, cancellationToken);

        return RespuestaConsultaRepositorio<ReporteCuotasCobradasItemDto>.ConPaginacion(
            datos, totalRegistros, pagina, tamanoPagina);
    }

    private async Task<RespuestaConsultaRepositorio<ReporteCuotasCobradasItemDto>> ConsultarSinPaginacion(
        ReporteCuotasCobradasConsultaRequest request,
        DateTime fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken)
    {
        var exportRequest = new ReporteCuotasCobradasExportarRequest(
            request.FechaDesde,
            request.FechaHasta,
            request.Sponsors,
            request.GruposProducto,
            request.Productos,
            request.Planes,
            request.Zonificaciones)
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };

        var datos = await _repositorio.ConsultarCuotasCobradasParaExportarAsync(
            exportRequest, fechaDesde, fechaHasta, cancellationToken);

        return RespuestaConsultaRepositorio<ReporteCuotasCobradasItemDto>.SinPaginacion(datos);
    }
}

