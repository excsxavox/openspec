using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Contratos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener una zonificación de venta por su ID
/// </summary>
public class ObtenerZonificacionVentaCasoDeUso
{
    private readonly IZonificacionVentaRepositorio _repositorio;
    private readonly ILogger<ObtenerZonificacionVentaCasoDeUso> _logger;

    public ObtenerZonificacionVentaCasoDeUso(
        IZonificacionVentaRepositorio repositorio,
        ILogger<ObtenerZonificacionVentaCasoDeUso> logger)
    {
        _repositorio = repositorio;
        _logger = logger;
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
            _logger.LogInformation(
                "Obteniendo zonificación de venta {IdZonificacionVenta}",
                idZonificacionVenta);

            var zonificacion = await _repositorio.ObtenerPorIdAsync(
                idZonificacionVenta,
                cancellationToken);

            if (zonificacion == null)
            {
                _logger.LogWarning(
                    "Zonificación de venta {IdZonificacionVenta} no encontrada",
                    idZonificacionVenta);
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
                IdCompania: zonificacion.IdCompania);

            _logger.LogInformation(
                "Zonificación de venta {IdZonificacionVenta} obtenida exitosamente",
                idZonificacionVenta);

            return Resultado<ZonificacionVentaDto>.Exito(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error al obtener zonificación de venta {IdZonificacionVenta}: {Mensaje}",
                idZonificacionVenta,
                ex.Message);
            return Resultado<ZonificacionVentaDto>.Fallo($"Error al obtener zonificación: {ex.Message}");
        }
    }
}
