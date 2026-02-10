using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Aplicacion.Validaciones;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace Reportes.Aplicacion.CasosUso;

/// <summary>
/// Caso de uso para consultar ventas con filtros (con o sin paginación).
/// Unifica la lógica en un solo método que determina automáticamente el tipo de respuesta.
/// </summary>
public class ConsultarVentasCasoDeUso
{
    private readonly IVentaRepositorio _repositorio;
    private readonly ILogger<ConsultarVentasCasoDeUso> _logger;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio de ventas y el logger.
    /// </summary>
    public ConsultarVentasCasoDeUso(
        IVentaRepositorio repositorio,
        ILogger<ConsultarVentasCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la consulta de ventas. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// </summary>
    /// <param name="request">Filtros de la consulta</param>
    /// <param name="pagina">Página solicitada (opcional, null si no hay paginación)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional, null si no hay paginación)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>RespuestaConsultaRepositorio que encapsula todos los datos necesarios para construir la respuesta API</returns>
    /// <exception cref="ArgumentException">Si las fechas son inválidas o están fuera de rango</exception>
    public async Task<RespuestaConsultaRepositorio<ReporteVentasItemDto>> EjecutarAsync(
        ReporteVentasConsultaRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        // Validar y convertir fechas usando helper compartido (solo para validación)
        FechaHelper.ValidarFechaHastaObligatoria(request.FechaHasta, nameof(request));
        (_, _) = FechaHelper.ConvertirYValidarFechas(request.FechaDesde, request.FechaHasta);

        try
        {
            RespuestaConsultaRepositorio<ReporteVentasItemDto> respuestaRepositorio;

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                var (datos, totalRegistros) = await _repositorio.ConsultarVentasAsync(
                    request,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                respuestaRepositorio = RespuestaConsultaRepositorio<ReporteVentasItemDto>.ConPaginacion(
                    datos: datos,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value
                );
            }
            else
            {
                var requestExportar = new ReporteVentasExportarRequest(
                    FechaHasta: request.FechaHasta,
                    FechaDesde: request.FechaDesde,  // Puede ser null
                    Productos: request.Productos,
                    Planes: request.Planes,
                    Sponsors: request.Sponsors,
                    GrupoProducto: request.GrupoProducto,
                    Vendedores: request.Vendedores
                )
                {
                    FiltrosDinamicos = request.FiltrosDinamicos
                };

                var datos = await _repositorio.ConsultarVentasParaExportarAsync(
                    requestExportar,
                    cancellationToken
                );

                respuestaRepositorio = RespuestaConsultaRepositorio<ReporteVentasItemDto>.SinPaginacion(datos);
            }

            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar ventas: {Mensaje}", ex.Message);
            throw;
        }
    }
}

