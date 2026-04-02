using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Contratos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener una zonificación de venta por su ID
/// </summary>
public class ObtenerZonificacionVentaCasoDeUso
{
    private readonly IZonificacionVentaRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtenerZonificacionVentaCasoDeUso(
        IZonificacionVentaRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene una zonificación de venta por su ID
    /// </summary>
    public async Task<Resultado<ZonificacionVentaDto>> EjecutarAsync(
        Guid idZonificacionVenta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var zonificacion = await _repositorio.ObtenerPorIdAsync(
                idZonificacionVenta,
                cancellationToken);

            if (zonificacion == null)
            {
                return Resultado<ZonificacionVentaDto>.Fallo(
                    $"No se encontró la zonificación de venta con ID {idZonificacionVenta}");
            }

            var dto = new ZonificacionVentaDto(
                IdZonificacionVenta: zonificacion.IdZonificacionVenta,
                IdLugar: zonificacion.IdLugar,
                IdUsuario: zonificacion.IdUsuario,
                Activo: zonificacion.Activo,
                FechaCreacion: zonificacion.FechaCreacion,
                FechaModificacion: zonificacion.FechaModificacion,
                IdCompania: zonificacion.IdCompania,
                IdPerfil: zonificacion.IdPerfil,
                CodigoPerfil: zonificacion.CodigoPerfil,
                FechaInicioCambio: zonificacion.FechaInicioCambio,
                FechaFinCambio: zonificacion.FechaFinCambio);

            return Resultado<ZonificacionVentaDto>.Exito(dto);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener zonificación de venta",
                ex,
                new Dictionary<string, string>
                {
                    { "IdZonificacionVenta", idZonificacionVenta.ToString() },
                    { "Mensaje", ex.Message }
                });
            return Resultado<ZonificacionVentaDto>.Fallo($"Error al obtener zonificación: {ex.Message}");
        }
    }
}
