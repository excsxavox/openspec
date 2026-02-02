using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Aplicacion.Validaciones;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Aplicacion.CasosUso;

/// <summary>
/// Caso de uso para consultar cancelaciones con filtros (con o sin paginación).
/// Unifica la lógica en un solo método que determina automáticamente el tipo de respuesta.
/// </summary>
public class ConsultarCancelacionesCasoDeUso
{
    private readonly ICancelacionRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio de cancelaciones y el logger.
    /// </summary>
    public ConsultarCancelacionesCasoDeUso(
        ICancelacionRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de cancelaciones. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// </summary>
    /// <param name="request">Filtros de la consulta</param>
    /// <param name="pagina">Página solicitada (opcional, null si no hay paginación)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional, null si no hay paginación)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>RespuestaConsultaRepositorio que encapsula todos los datos necesarios para construir la respuesta API</returns>
    /// <exception cref="ArgumentException">Si las fechas son inválidas o están fuera de rango</exception>
    public async Task<RespuestaConsultaRepositorio<ReporteCancelacionesItemDto>> EjecutarAsync(
        ReporteCancelacionesConsultaRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        // Validar y convertir fechas usando helper compartido (solo para validación)
        FechaHelper.ValidarFechaHastaObligatoria(request.FechaHasta, nameof(request));
        (_, _) = FechaHelper.ConvertirYValidarFechas(request.FechaDesde, request.FechaHasta);

        try
        {
            RespuestaConsultaRepositorio<ReporteCancelacionesItemDto> respuestaRepositorio;

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                var (datos, totalRegistros) = await _repositorio.ConsultarCancelacionesAsync(
                    request,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                respuestaRepositorio = RespuestaConsultaRepositorio<ReporteCancelacionesItemDto>.ConPaginacion(
                    datos: datos,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value
                );
            }
            else
            {
                var requestExportar = new ReporteCancelacionesExportarRequest(
                    FechaHasta: request.FechaHasta,
                    FechaDesde: request.FechaDesde,
                    GruposProducto: request.GruposProducto,
                    Productos: request.Productos,
                    Planes: request.Planes,
                    Sponsors: request.Sponsors,
                    Vendedores: request.Vendedores,
                    TipoCancelacion: request.TipoCancelacion,
                    TipoReporte: request.TipoReporte
                )
                {
                    FiltrosDinamicos = request.FiltrosDinamicos
                };

                var datos = await _repositorio.ConsultarCancelacionesParaExportarAsync(
                    requestExportar,
                    cancellationToken
                );

                respuestaRepositorio = RespuestaConsultaRepositorio<ReporteCancelacionesItemDto>.SinPaginacion(datos);
            }

            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar cancelaciones",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }
}

