using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Contratos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar zonificaciones de venta
/// </summary>
public class ConsultarZonificacionVentaCasoDeUso
{
    private readonly IZonificacionVentaRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarZonificacionVentaCasoDeUso(
        IZonificacionVentaRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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

            return Resultado<object>.Exito(dtos);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar zonificaciones de venta",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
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
            IdCompania: entidad.IdCompania,
            IdPerfil: entidad.IdPerfil,
            CodigoPerfil: entidad.CodigoPerfil,
            FechaInicioCambio: entidad.FechaInicioCambio,
            FechaFinCambio: entidad.FechaFinCambio);
    }
}
