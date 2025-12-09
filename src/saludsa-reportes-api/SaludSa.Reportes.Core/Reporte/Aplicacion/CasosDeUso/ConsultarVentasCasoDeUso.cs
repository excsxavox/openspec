using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Helpers;

namespace Reportes.Aplicacion.CasosUso;

/// <summary>
/// Caso de uso para consultar ventas con filtros (con o sin paginación).
/// Unifica la lógica en un solo método que determina automáticamente el tipo de respuesta.
/// </summary>
public class ConsultarVentasCasoDeUso
{
    private readonly IVentaRepositorio _repositorio;
    private readonly ILogger<ConsultarVentasCasoDeUso> _logger;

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
    public async Task<RespuestaConsultaRepositorio<ReporteVentasItemDto>> EjecutarAsync(
        ReporteVentasConsultaRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        // Validación de fechas (lógica de negocio)
        if (request.FechaDesde.HasValue && request.FechaHasta.HasValue && 
            request.FechaDesde > request.FechaHasta)
        {
            throw new ArgumentException("La fecha Desde no puede ser mayor que la fecha Hasta", nameof(request));
        }

        // Nota: Las validaciones de paginación se realizan automáticamente mediante el atributo [ValidarPaginacion]
        // en el controlador, antes de que llegue a este caso de uso.

        try
        {
            RespuestaConsultaRepositorio<ReporteVentasItemDto> respuestaRepositorio;

            // Determinar si es consulta paginada o no
            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                _logger.LogInformation(
                    "Ejecutando consulta CON paginación - Página: {Pagina}, Tamaño: {TamanoPagina}",
                    pagina.Value, tamanoPagina.Value);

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

                _logger.LogInformation(
                    "Consulta completada CON paginación - Total registros: {Total}, Página: {Pagina}",
                    totalRegistros, pagina.Value);
            }
            else
            {
                _logger.LogInformation("Ejecutando consulta SIN paginación");

                var datos = await _repositorio.ConsultarVentasParaExportarAsync(
                    new ReporteVentasExportarRequest(
                        request.SponsorIds,
                        request.TipoProductoId,
                        request.ProductoId,
                        request.PlanId,
                        request.AgenciaId,
                        request.Ciudad,
                        request.Provincia,
                        request.FechaDesde,
                        request.FechaHasta
                    ),
                    cancellationToken
                );

                respuestaRepositorio = RespuestaConsultaRepositorio<ReporteVentasItemDto>.SinPaginacion(datos);

                _logger.LogInformation(
                    "Consulta completada SIN paginación - Total registros: {Total}",
                    datos.Count);
            }

            // Retornar la respuesta del repositorio encapsulada
            // El helper en el controlador construirá la respuesta API apropiada
            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar ventas: {Mensaje}", ex.Message);
            throw;
        }
    }
}

