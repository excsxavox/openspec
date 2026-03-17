using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace Reportes.Aplicacion.CasosUso;

/// <summary>
/// Caso de uso para consultar siniestros con filtros (con o sin paginación).
/// Unifica la lógica en un solo método que determina automáticamente el tipo de respuesta.
/// </summary>
public class ConsultarSiniestrosCasoDeUso
{
    private const int LongitudIdentificacionTitular = 10;
    private const string MensajeErrorLongitudIdentificacionTitular = "La identificación del titular debe tener 10 o 13 caracteres.";
    private const string MensajeErrorIdentificacionTitularNoNumerica = "La identificación del titular debe ser numérica.";
    private const string MensajeErrorConsultarReporteSiniestros = "Error al consultar el reporte de siniestros";

    private readonly ISiniestrosRepositorio _repositorio;
    private readonly ILogger<ConsultarSiniestrosCasoDeUso> _logger;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio de siniestros y el logger.
    /// </summary>
    public ConsultarSiniestrosCasoDeUso(
        ISiniestrosRepositorio repositorio,
        ILogger<ConsultarSiniestrosCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la consulta de siniestros. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// </summary>
    /// <param name="request">Filtros de la consulta</param>
    /// <param name="pagina">Página solicitada (opcional, null si no hay paginación)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional, null si no hay paginación)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>RespuestaConsultaRepositorio que encapsula todos los datos necesarios para construir la respuesta API</returns>
    /// <exception cref="ArgumentException">Si las fechas son inválidas o la identificación del titular no cumple con los requisitos</exception>
    public async Task<RespuestaConsultaRepositorio<ReporteSiniestrosItemDto>> EjecutarAsync(
        ReporteSiniestrosConsultaRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        // Validar que las fechas sean obligatorias solo si no se ingresa Titular
        bool tieneFiltroTitular = !string.IsNullOrWhiteSpace(request.IdentificacionTitular) ||
                                  !string.IsNullOrWhiteSpace(request.NombreTitular);

        if (!tieneFiltroTitular)
        {
            FechaHelper.ValidarFechaHastaObligatoria(request.FechaHasta, nameof(request.FechaHasta));
        }

        if (!string.IsNullOrWhiteSpace(request.FechaHasta))
        {
            (_, _) = FechaHelper.ConvertirYValidarFechas(request.FechaDesde, request.FechaHasta!);
        }
        else if (!string.IsNullOrWhiteSpace(request.FechaDesde))
        {
            // Si envían Desde sin Hasta, se requiere Hasta
            FechaHelper.ValidarFechaHastaObligatoria(request.FechaHasta, nameof(request.FechaHasta));
        }

        // Validar IdentificacionTitular (si se proporciona)
        ValidarIdentificacionTitular(request.IdentificacionTitular);

        try
        {
            RespuestaConsultaRepositorio<ReporteSiniestrosItemDto> respuestaRepositorio;

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                var (datos, totalRegistros) = await _repositorio.ConsultarSiniestrosAsync(
                    request,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                respuestaRepositorio = RespuestaConsultaRepositorio<ReporteSiniestrosItemDto>.ConPaginacion(
                    datos: datos,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value
                );
            }
            else
            {
                var requestExportar = new ReporteSiniestrosExportarRequest(
                    FechaHasta: request.FechaHasta,
                    FechaDesde: request.FechaDesde,  // Puede ser null
                    Sponsors: request.Sponsors,
                    GruposProducto: request.GruposProducto,
                    Productos: request.Productos,
                    Planes: request.Planes,
                    IdentificacionTitular: request.IdentificacionTitular,
                    NombreTitular: request.NombreTitular,
                    EstadoSiniestro: request.EstadoSiniestro,
                    GrupoEstado: request.GrupoEstado,
                    Transaccion: request.Transaccion,
                    SeleccionadoTodos: request.SeleccionadoTodos
                );

                var datos = await _repositorio.ConsultarSiniestrosParaExportarAsync(
                    requestExportar,
                    cancellationToken
                );

                respuestaRepositorio = RespuestaConsultaRepositorio<ReporteSiniestrosItemDto>.SinPaginacion(datos);
            }

            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar siniestros: {Mensaje}", ex.Message);
            throw new InvalidOperationException($"{MensajeErrorConsultarReporteSiniestros}: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Valida que la identificación del titular sea numérica y tenga exactamente 10 caracteres
    /// </summary>
    private static void ValidarIdentificacionTitular(string? identificacionTitular)
    {
        if (string.IsNullOrWhiteSpace(identificacionTitular))
            return;

        if (identificacionTitular.Length != LongitudIdentificacionTitular && identificacionTitular.Length != 13)
        {
            throw new ArgumentException(MensajeErrorLongitudIdentificacionTitular);
        }

        if (!identificacionTitular.All(char.IsDigit))
        {
            throw new ArgumentException(MensajeErrorIdentificacionTitularNoNumerica);
        }
    }

}
