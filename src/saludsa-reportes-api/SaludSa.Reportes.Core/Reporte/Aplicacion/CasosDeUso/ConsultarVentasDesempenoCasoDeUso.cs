using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Aplicacion.Validaciones;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace Reportes.Aplicacion.CasosUso;

/// <summary>
/// Caso de uso para consultar ventas y desempeño con filtros (con o sin paginación).
/// Unifica la lógica en un solo método que determina automáticamente el tipo de respuesta.
/// </summary>
public class ConsultarVentasDesempenoCasoDeUso
{
    private readonly IVentasDesempenoRepositorio _repositorio;
    private readonly ILogger<ConsultarVentasDesempenoCasoDeUso> _logger;

    public ConsultarVentasDesempenoCasoDeUso(
        IVentasDesempenoRepositorio repositorio,
        ILogger<ConsultarVentasDesempenoCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la consulta de ventas y desempeño. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// </summary>
    /// <param name="request">Filtros de la consulta</param>
    /// <param name="pagina">Página solicitada (opcional, null si no hay paginación)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional, null si no hay paginación)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>RespuestaConsultaRepositorio que encapsula todos los datos necesarios para construir la respuesta API</returns>
    /// <exception cref="ArgumentException">Si las fechas son inválidas o están fuera de rango</exception>
    public async Task<RespuestaConsultaRepositorio<ReporteVentasDesempenoItemDto>> EjecutarAsync(
        ReporteVentasDesempenoConsultaRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        // Validar y convertir fechas usando helper compartido (solo para validación)
        FechaHelper.ValidarFechaHastaObligatoria(request.FechaHasta, nameof(request));
        (_, _) = FechaHelper.ConvertirYValidarFechas(request.FechaDesde, request.FechaHasta);

        try
        {
            RespuestaConsultaRepositorio<ReporteVentasDesempenoItemDto> respuestaRepositorio;

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                var (datos, totalRegistros) = await _repositorio.ConsultarVentasDesempenoAsync(
                    request,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                respuestaRepositorio = RespuestaConsultaRepositorio<ReporteVentasDesempenoItemDto>.ConPaginacion(
                    datos: datos,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value
                );
            }
            else
            {
                var requestExportar = new ReporteVentasDesempenoExportarRequest(
                    FechaHasta: request.FechaHasta,
                    FechaDesde: request.FechaDesde,
                    Productos: request.Productos,
                    Planes: request.Planes,
                    Sponsors: request.Sponsors,
                    Vendedores: request.Vendedores,
                    GruposProducto: request.GruposProducto,
                    Region: request.Region,
                    Zona: request.Zona,
                    Agencia: request.Agencia
                )
                {
                    FiltrosDinamicos = request.FiltrosDinamicos
                };

                var datos = await _repositorio.ConsultarVentasDesempenoParaExportarAsync(
                    requestExportar,
                    cancellationToken
                );

                respuestaRepositorio = RespuestaConsultaRepositorio<ReporteVentasDesempenoItemDto>.SinPaginacion(datos);
            }

            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar ventas y desempeno. Request: FechaDesde={FechaDesde}, FechaHasta={FechaHasta}, Paginado={Paginado}. Mensaje: {Mensaje}", 
                request.FechaDesde, request.FechaHasta, pagina.HasValue, ex.Message);
            throw new InvalidOperationException($"Error al consultar ventas y desempeno: {ex.Message}", ex);
        }
    }
}

