using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Contratos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener las zonificaciones asignadas a un usuario
/// </summary>
public class ObtenerZonificacionesPorUsuarioCasoDeUso
{
    private readonly IZonificacionVentaRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtenerZonificacionesPorUsuarioCasoDeUso(
        IZonificacionVentaRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene las zonificaciones asignadas a un usuario
    /// </summary>
    public async Task<Resultado<List<ZonificacionVentaDto>>> EjecutarAsync(
        Guid idUsuario,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var zonificaciones = await _repositorio.ObtenerPorUsuarioAsync(
                idUsuario,
                idCompania,
                cancellationToken);

            var dtos = zonificaciones.Select(z => new ZonificacionVentaDto(
                IdZonificacionVenta: z.IdZonificacionVenta,
                IdLugar: z.IdLugar,
                IdUsuario: z.IdUsuario,
                Activo: z.Activo,
                FechaCreacion: z.FechaCreacion,
                FechaModificacion: z.FechaModificacion,
                IdCompania: z.IdCompania,
                IdPerfil: z.IdPerfil,
                CodigoPerfil: z.CodigoPerfil,
                FechaInicioCambio: z.FechaInicioCambio,
                FechaFinCambio: z.FechaFinCambio)).ToList();

            return Resultado<List<ZonificacionVentaDto>>.Exito(dtos);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener zonificaciones para usuario",
                ex,
                new Dictionary<string, string>
                {
                    { "IdUsuario", idUsuario.ToString() },
                    { "Mensaje", ex.Message }
                });
            return Resultado<List<ZonificacionVentaDto>>.Fallo($"Error al obtener zonificaciones: {ex.Message}");
        }
    }
}
