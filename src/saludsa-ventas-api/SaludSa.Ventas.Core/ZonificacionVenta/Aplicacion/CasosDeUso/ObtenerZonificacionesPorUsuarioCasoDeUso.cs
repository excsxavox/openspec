using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Contratos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener las zonificaciones asignadas a un usuario
/// </summary>
public class ObtenerZonificacionesPorUsuarioCasoDeUso
{
    private readonly IZonificacionVentaRepositorio _repositorio;
    private readonly ILogger<ObtenerZonificacionesPorUsuarioCasoDeUso> _logger;

    public ObtenerZonificacionesPorUsuarioCasoDeUso(
        IZonificacionVentaRepositorio repositorio,
        ILogger<ObtenerZonificacionesPorUsuarioCasoDeUso> logger)
    {
        _repositorio = repositorio;
        _logger = logger;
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
            _logger.LogInformation(
                "Obteniendo zonificaciones para usuario {IdUsuario}",
                idUsuario);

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
                IdCompania: z.IdCompania)).ToList();

            _logger.LogInformation(
                "Se encontraron {Cantidad} zonificaciones para usuario {IdUsuario}",
                dtos.Count,
                idUsuario);

            return Resultado<List<ZonificacionVentaDto>>.Exito(dtos);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error al obtener zonificaciones para usuario {IdUsuario}: {Mensaje}",
                idUsuario,
                ex.Message);
            return Resultado<List<ZonificacionVentaDto>>.Fallo($"Error al obtener zonificaciones: {ex.Message}");
        }
    }
}
