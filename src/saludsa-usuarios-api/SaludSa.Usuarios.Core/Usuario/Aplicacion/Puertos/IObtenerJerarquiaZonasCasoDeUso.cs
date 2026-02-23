using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de obtener la jerarquía de zonas
/// </summary>
public interface IObtenerJerarquiaZonasCasoDeUso
{
    /// <summary>
    /// Ejecuta el caso de uso para obtener la jerarquía completa de zonas de un tenant
    /// </summary>
    /// <param name="idCompania">ID del tenant (IdTenant de CompaniaNegocio)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con la jerarquía completa de zonas</returns>
    Task<JerarquiaZonasRespuesta> EjecutarAsync(Guid idCompania, CancellationToken cancellationToken = default);
}
