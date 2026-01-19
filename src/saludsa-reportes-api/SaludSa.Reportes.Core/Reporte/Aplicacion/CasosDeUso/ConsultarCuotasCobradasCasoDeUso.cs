using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar el Reporte de Cuotas Cobradas
/// Respeta las reglas de complejidad ciclomática (max 10) y cognitiva (max 15)
/// </summary>
public class ConsultarCuotasCobradasCasoDeUso
{
    private readonly ICuotasCobradasRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarCuotasCobradasCasoDeUso(
        ICuotasCobradasRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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
            var respuesta = await EjecutarConsultaSegunPaginacion(
                request, fechaDesde, fechaHasta, pagina, tamanoPagina, cancellationToken);

            return respuesta;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar Cuotas Cobradas",
                ex,
                new Dictionary<string, string>
                {
                    { "FechaDesde", request.FechaDesde ?? string.Empty },
                    { "FechaHasta", request.FechaHasta ?? string.Empty },
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    // Métodos privados para reducir complejidad ciclomática

    private static void ValidarRequest(ReporteCuotasCobradasConsultaRequest request)
    {
        // FechaDesde es opcional, solo validar FechaHasta
        if (string.IsNullOrWhiteSpace(request.FechaHasta))
            throw new ArgumentException(MensajesValidacion.CampoFechaHastaObligatorio, nameof(request));
    }

    private static (DateTime? fechaDesde, DateTime fechaHasta) ConvertirYValidarFechas(
        ReporteCuotasCobradasConsultaRequest request)
    {
        DateTime? fechaDesde = null;
        if (!string.IsNullOrWhiteSpace(request.FechaDesde))
        {
            fechaDesde = ConvertirFecha(request.FechaDesde, "FechaDesde");
        }

        var fechaHasta = ConvertirFecha(request.FechaHasta, "FechaHasta");

        if (fechaDesde.HasValue && fechaDesde.Value > fechaHasta)
        {
            throw new ArgumentException(
                $"La fecha 'Desde' ({request.FechaDesde}) no puede ser mayor que 'Hasta' ({request.FechaHasta})");
        }

        return (fechaDesde, fechaHasta);
    }

    private static DateTime ConvertirFecha(string fecha, string nombreCampo)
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
        DateTime? fechaDesde,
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
        DateTime? fechaDesde,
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
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken)
    {
        var exportRequest = new ReporteCuotasCobradasExportarRequest(
            FechaHasta: request.FechaHasta,
            FechaDesde: request.FechaDesde,  // Puede ser null
            Sponsors: request.Sponsors,
            GruposProducto: request.GruposProducto,
            Productos: request.Productos,
            Planes: request.Planes,
            Zonificaciones: request.Zonificaciones)
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };

        var datos = await _repositorio.ConsultarCuotasCobradasParaExportarAsync(
            exportRequest, fechaDesde, fechaHasta, cancellationToken);

        return RespuestaConsultaRepositorio<ReporteCuotasCobradasItemDto>.SinPaginacion(datos);
    }
}

