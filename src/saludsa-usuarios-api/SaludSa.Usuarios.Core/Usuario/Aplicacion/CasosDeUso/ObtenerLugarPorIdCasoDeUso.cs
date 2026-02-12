using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un lugar por su ID con su información completa
/// </summary>
public class ObtenerLugarPorIdCasoDeUso
{
    private readonly ILugarRepositorio _lugarRepositorio;
    private readonly ILogger<ObtenerLugarPorIdCasoDeUso> _logger;

    /// <summary>
    /// Constructor del caso de uso para obtener lugar por ID
    /// </summary>
    /// <param name="lugarRepositorio">Repositorio para acceso a lugares</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public ObtenerLugarPorIdCasoDeUso(
        ILugarRepositorio lugarRepositorio,
        ILogger<ObtenerLugarPorIdCasoDeUso> logger)
    {
        _lugarRepositorio = lugarRepositorio ?? throw new ArgumentNullException(nameof(lugarRepositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta el caso de uso para obtener un lugar por su ID
    /// </summary>
    /// <param name="idLugar">ID del lugar a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Detalle completo del lugar</returns>
    /// <exception cref="ArgumentException">Si el ID del lugar es inválido</exception>
    /// <exception cref="EntidadNoEncontradaExcepcion">Si el lugar no existe</exception>
    public async Task<LugarDetalleDto> EjecutarAsync(
        Guid idLugar,
        CancellationToken cancellationToken = default)
    {
        if (idLugar == Guid.Empty)
        {
            throw new ArgumentException("El ID del lugar es requerido", nameof(idLugar));
        }

        try
        {
            var lugar = await _lugarRepositorio.ObtenerPorIdAsync(idLugar, cancellationToken);

            if (lugar == null)
            {
                throw new EntidadNoEncontradaExcepcion("Lugar", $"No se encontró el lugar con ID: {idLugar}");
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
        catch (EntidadNoEncontradaExcepcion)
        {
            throw;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener lugar por ID: {IdLugar}", idLugar);
            }
            // En caso de error genérico, lanzar como NotFound con mensaje limpio
            throw new EntidadNoEncontradaExcepcion("Lugar", $"No se encontró el lugar con ID: {idLugar}");
        }
    }
}
