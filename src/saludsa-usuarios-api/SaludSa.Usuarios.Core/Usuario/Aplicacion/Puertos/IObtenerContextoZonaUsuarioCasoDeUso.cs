using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de obtener el contexto de zona del usuario
/// </summary>
public interface IObtenerContextoZonaUsuarioCasoDeUso
{
    /// <summary>
    /// Obtiene el contexto de zona del usuario (id_zona, es_ultimo_nivel, ids_zonas_visibles)
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Contexto con IdZona, EsUltimoNivel e IdsZonasVisibles</returns>
    Task<ContextoZonaUsuarioDto> EjecutarAsync(Guid idUsuario, CancellationToken cancellationToken = default);
}
