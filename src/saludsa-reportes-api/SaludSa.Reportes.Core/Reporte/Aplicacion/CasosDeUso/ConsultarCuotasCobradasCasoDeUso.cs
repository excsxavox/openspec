using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Aplicacion.Validaciones;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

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
        var (fechaDesde, fechaHasta) = FechaHelper.ConvertirYValidarFechas(request.FechaDesde, request.FechaHasta);

        try
        {
            var respuesta = await EjecutarConsultaSegunPaginacion(
                request, fechaDesde, fechaHasta, pagina, tamanoPagina, cancellationToken);

            return respuesta;
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ex is not ArgumentException)
        {
            const string mensaje = "Error al consultar Cuotas Cobradas";
            _loggerEventGrid.Error(
                mensaje,
                ex,
                new Dictionary<string, string>
                {
                    { "FechaDesde", request.FechaDesde ?? string.Empty },
                    { "FechaHasta", request.FechaHasta ?? string.Empty },
                    { "Mensaje", ex.Message }
                });
            throw new ErrorOperacionException(mensaje, ex);
        }
    }

    // Métodos privados para reducir complejidad ciclomática

    private static void ValidarRequest(ReporteCuotasCobradasConsultaRequest request)
    {
        FechaHelper.ValidarFechaHastaObligatoria(request.FechaHasta, nameof(request));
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
            Zonificaciones: request.Zonificaciones,
            SeleccionadoTodos: request.SeleccionadoTodos)
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };

        var datos = await _repositorio.ConsultarCuotasCobradasParaExportarAsync(
            exportRequest, fechaDesde, fechaHasta, cancellationToken);

        return RespuestaConsultaRepositorio<ReporteCuotasCobradasItemDto>.SinPaginacion(datos);
    }
}

