using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Aplicacion.Validaciones;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Aplicacion.CasosUso;

/// <summary>
/// Caso de uso para consultar digitalización con filtros (con o sin paginación).
/// Unifica la lógica en un solo método que determina automáticamente el tipo de respuesta.
/// </summary>
public class ConsultarDigitalizacionCasoDeUso
{
    private readonly IDigitalizacionRepositorio _repositorio;
    private readonly ILoggerPort? _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio de digitalización.
    /// </summary>
    /// <param name="repositorio">Repositorio de digitalización</param>
    /// <param name="loggerEventGrid">Logger opcional para Event Grid</param>
    public ConsultarDigitalizacionCasoDeUso(
        IDigitalizacionRepositorio repositorio,
        ILoggerPort? loggerEventGrid = null)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid;
    }

    /// <summary>
    /// Ejecuta la consulta de digitalización. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// </summary>
    /// <param name="request">Filtros de la consulta</param>
    /// <param name="pagina">Página solicitada (opcional, null si no hay paginación)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional, null si no hay paginación)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>RespuestaConsultaRepositorio que encapsula todos los datos necesarios para construir la respuesta API</returns>
    /// <exception cref="ArgumentException">Si las fechas son inválidas o están fuera de rango</exception>
    public async Task<RespuestaConsultaRepositorio<ReporteDigitalizacionItemDto>> EjecutarAsync(
        ReporteDigitalizacionConsultaRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        // Cuando identificacionTitular tiene valor, se busca solo por IDENTIFICACION_TITULAR (sin filtro de fechas).
        // En ese caso fechaHasta es opcional. Si no tiene identificacionTitular, fechaHasta es obligatoria.
        var buscaSoloPorIdentificacion = !string.IsNullOrWhiteSpace(request.IdentificacionTitular);
        if (!buscaSoloPorIdentificacion)
        {
            FechaHelper.ValidarFechaHastaObligatoria(request.FechaHasta, nameof(request));
            (_, _) = FechaHelper.ConvertirYValidarFechas(request.FechaDesde, request.FechaHasta!);
        }

        try
        {
            RespuestaConsultaRepositorio<ReporteDigitalizacionItemDto> respuestaRepositorio;

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                var (datos, totalRegistros) = await _repositorio.ConsultarDigitalizacionAsync(
                    request,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                respuestaRepositorio = RespuestaConsultaRepositorio<ReporteDigitalizacionItemDto>.ConPaginacion(
                    datos: datos,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value
                );
            }
            else
            {
                var requestExportar = new ReporteDigitalizacionExportarRequest(
                    request.FechaHasta,
                    request.FechaDesde,
                    request.Productos,
                    request.Planes,
                    request.Sponsors,
                    request.Estado,
                    request.IdentificacionTitular,
                    request.Documentos,
                    GruposProducto: request.GruposProducto,
                    SeleccionadoTodos: request.SeleccionadoTodos
                )
                {
                    FiltrosDinamicos = request.FiltrosDinamicos
                };

                var datos = await _repositorio.ConsultarDigitalizacionParaExportarAsync(
                    requestExportar,
                    cancellationToken
                );

                respuestaRepositorio = RespuestaConsultaRepositorio<ReporteDigitalizacionItemDto>.SinPaginacion(datos);
            }

            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            var mensajeContextual = $"Error al consultar digitalización. FechaDesde: {request.FechaDesde}, FechaHasta: {request.FechaHasta}, " +
                $"Pagina: {pagina?.ToString() ?? "N/A"}, TamanoPagina: {tamanoPagina?.ToString() ?? "N/A"}";
            
            _loggerEventGrid?.Error("Error al consultar digitalización", ex);
            throw new ErrorOperacionException(mensajeContextual, ex);
        }
    }

}
