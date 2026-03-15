using System.Text.Json;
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
        // Validar y convertir fechas usando helper compartido (solo para validación)
        FechaHelper.ValidarFechaHastaObligatoria(request.FechaHasta, nameof(request));
        (_, _) = FechaHelper.ConvertirYValidarFechas(request.FechaDesde, request.FechaHasta);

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
                var filtrosDinamicos = ConsolidarZonificacionEnFiltrosDinamicos(request);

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
                    FiltrosDinamicos = filtrosDinamicos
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

    /// <summary>
    /// Consolida Region, Zona, Agencia y Asesor en FiltrosDinamicos.
    /// Respeta seleccionadoTodos: si contiene "región"/"zona"/"agencia"/"asesor" no se agrega ese filtro.
    /// </summary>
    internal static Dictionary<string, JsonElement>? ConsolidarZonificacionEnFiltrosDinamicos(
        ReporteDigitalizacionFiltrosRequest request)
    {
        var seleccionados = request.SeleccionadoTodos?
            .Select(s => s?.Trim().ToLowerInvariant())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Cast<string>()
            .ToHashSet(StringComparer.OrdinalIgnoreCase) ?? new HashSet<string>();

        var dict = request.FiltrosDinamicos != null
            ? new Dictionary<string, JsonElement>(request.FiltrosDinamicos)
            : new Dictionary<string, JsonElement>();

        var regionTodos = seleccionados.Contains("región") || seleccionados.Contains("region");
        if (request.Region?.Count > 0 && !regionTodos)
            dict["region"] = JsonSerializer.SerializeToElement(request.Region);
        if (request.Zona?.Count > 0 && !seleccionados.Contains("zona"))
            dict["zona"] = JsonSerializer.SerializeToElement(request.Zona);
        if (request.Agencia?.Count > 0 && !seleccionados.Contains("agencia"))
            dict["agencia"] = JsonSerializer.SerializeToElement(request.Agencia);
        if (request.Asesor?.Count > 0 && !seleccionados.Contains("asesor"))
            dict["asesor"] = JsonSerializer.SerializeToElement(request.Asesor);

        return dict.Count > 0 ? dict : null;
    }
}
