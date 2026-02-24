using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener una zona por su ID con su información completa
/// </summary>
public class ObtenerZonaPorIdCasoDeUso : IObtenerZonaPorIdCasoDeUso
{
    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del caso de uso para obtener zona por ID
    /// </summary>
    /// <param name="jerarquiaZonaRepositorio">Repositorio para acceso a zonas</param>
    /// <param name="loggerEventGrid">Logger para registro de excepciones</param>
    public ObtenerZonaPorIdCasoDeUso(
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio ?? throw new ArgumentNullException(nameof(jerarquiaZonaRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta el caso de uso para obtener una zona por su ID
    /// </summary>
    /// <param name="idZona">ID de la zona a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Detalle completo de la zona</returns>
    /// <exception cref="ArgumentException">Si el ID de la zona es inválido</exception>
    /// <exception cref="EntidadNoEncontradaException">Si la zona no existe</exception>
    public async Task<ZonaDetalleDto> EjecutarAsync(
        Guid idZona,
        CancellationToken cancellationToken = default)
    {
        if (idZona == Guid.Empty)
        {
            throw new ArgumentException("El ID de la zona es requerido", nameof(idZona));
        }

        try
        {
            var zona = await _jerarquiaZonaRepositorio.ObtenerPorIdAsync(idZona, cancellationToken);

            if (zona == null)
            {
                throw new EntidadNoEncontradaException("Zona", $"No se encontró la zona con ID: {idZona}");
            }

            return new ZonaDetalleDto(
                IdZona: zona.IdZona,
                IdCompania: zona.IdCompania,
                IdZonaPadre: zona.IdZonaPadre,
                TipoZona: zona.TipoZona,
                NombreZona: zona.NombreZona,
                RutaZona: zona.RutaZona,
                Nivel: zona.Nivel,
                Activo: zona.Activo
            );
        }
        catch (EntidadNoEncontradaException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener zona por ID", ex);
            throw new ErrorOperacionException("Error al obtener la zona", ex);
        }
    }
}
