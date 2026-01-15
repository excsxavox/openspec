using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Contratos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar zonificaciones de venta
/// </summary>
public class ConsultarZonificacionVentaCasoDeUso
{
    private readonly IZonificacionVentaRepositorio _repositorio;
    private readonly ILogger<ConsultarZonificacionVentaCasoDeUso> _logger;

    public ConsultarZonificacionVentaCasoDeUso(
        IZonificacionVentaRepositorio repositorio,
        ILogger<ConsultarZonificacionVentaCasoDeUso> logger)
    {
        _repositorio = repositorio;
        _logger = logger;
    }

    /// <summary>
    /// Ejecuta la consulta de zonificaciones con filtros y paginación opcional
    /// </summary>
    public async Task<Resultado<object>> EjecutarAsync(
        ConsultarZonificacionVentaRequest request,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Consultando zonificaciones de venta con filtros");

            var filtros = new ConsultarZonificacionVentaFiltros(
                IdCompania: request.IdCompania,
                IdZonificacionVenta: request.IdZonificacionVenta,
                IdUsuario: request.IdUsuario,
                IdLugar: request.IdLugar,
                Activo: request.Activo,
                FechaCreacionDesde: request.FechaCreacionDesde,
                FechaCreacionHasta: request.FechaCreacionHasta);

            // Si hay paginación, consultar con paginación
            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                var (datos, totalRegistros) = await _repositorio.ConsultarAsync(
                    filtros,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                var dtosPaginados = datos.Select(MapearADto).ToList();

                _logger.LogInformation(
                    "Se encontraron {Total} zonificaciones (página {Pagina} de {TotalPaginas})",
                    totalRegistros,
                    pagina.Value,
                    (int)Math.Ceiling((double)totalRegistros / tamanoPagina.Value));

                return Resultado<object>.Exito(new
                {
                    Datos = dtosPaginados,
                    TotalRegistros = totalRegistros,
                    Pagina = pagina.Value,
                    TamanoPagina = tamanoPagina.Value,
                    TotalPaginas = (int)Math.Ceiling((double)totalRegistros / tamanoPagina.Value)
                });
            }

            // Sin paginación, retornar todos los resultados
            var todos = await _repositorio.ConsultarTodosAsync(filtros, cancellationToken);
            var dtos = todos.Select(MapearADto).ToList();

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Se encontraron {Total} zonificaciones", dtos.Count);
            }

            return Resultado<object>.Exito(dtos);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al consultar zonificaciones de venta: {Mensaje}", ex.Message);
            }
            return Resultado<object>.Fallo($"Error al consultar zonificaciones: {ex.Message}");
        }
    }

    private static ZonificacionVentaDto MapearADto(Entidades.ZonificacionVenta entidad)
    {
        return new ZonificacionVentaDto(
            IdZonificacionVenta: entidad.IdZonificacionVenta,
            IdLugar: entidad.IdLugar,
            IdUsuario: entidad.IdUsuario,
            Activo: entidad.Activo,
            FechaCreacion: entidad.FechaCreacion,
            FechaModificacion: entidad.FechaModificacion,
            IdCompania: entidad.IdCompania);
    }
}
