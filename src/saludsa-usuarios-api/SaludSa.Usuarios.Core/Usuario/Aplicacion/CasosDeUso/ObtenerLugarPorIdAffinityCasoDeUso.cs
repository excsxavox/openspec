using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un lugar por su IdAffinity (tabla Lugares).
/// El IdAffinity coincide con el valor que envía el frontend en los filtros de zonificación.
/// </summary>
public class ObtenerLugarPorIdAffinityCasoDeUso : IObtenerLugarPorIdAffinityCasoDeUso
{
    private readonly ILugarRepositorio _lugarRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del caso de uso para obtener lugar por IdAffinity.
    /// </summary>
    /// <param name="lugarRepositorio">Repositorio para acceso a lugares.</param>
    /// <param name="loggerEventGrid">Logger para registro de excepciones.</param>
    public ObtenerLugarPorIdAffinityCasoDeUso(
        ILugarRepositorio lugarRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _lugarRepositorio = lugarRepositorio ?? throw new ArgumentNullException(nameof(lugarRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene un lugar por su IdAffinity.
    /// </summary>
    /// <param name="idAffinity">IdAffinity del lugar (coincide con el enviado por el frontend).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Detalle del lugar o null si no se encuentra.</returns>
    public async Task<LugarDetalleDto?> EjecutarAsync(
        int idAffinity,
        CancellationToken cancellationToken = default)
    {
        if (idAffinity <= 0)
        {
            return null;
        }

        try
        {
            var lugar = await _lugarRepositorio.ObtenerPorIdAffinityAsync(idAffinity, cancellationToken);

            if (lugar == null)
            {
                return null;
            }

            return new LugarDetalleDto(
                IdLugar: lugar.IdLugar,
                IdCompania: lugar.IdCompania,
                IdZona: lugar.IdZona,
                IdLugarPadre: lugar.IdLugarPadre,
                CodigoLugar: lugar.CodigoLugar,
                NombreLugar: lugar.NombreLugar,
                Activo: lugar.Activo,
                IdAffinity: lugar.IdAffinity
            );
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener lugar por IdAffinity", ex);
            return null;
        }
    }
}
