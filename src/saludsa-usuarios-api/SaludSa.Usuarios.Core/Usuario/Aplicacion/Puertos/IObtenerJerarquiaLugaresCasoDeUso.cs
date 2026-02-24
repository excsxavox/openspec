using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de obtener la jerarquía de lugares
/// </summary>
public interface IObtenerJerarquiaLugaresCasoDeUso
{
    /// <summary>
    /// Ejecuta el caso de uso para obtener la jerarquía completa de lugares de un tenant
    /// </summary>
    /// <param name="idCompania">ID del tenant (IdTenant de CompaniaNegocio)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con la jerarquía completa de lugares</returns>
    Task<JerarquiaLugaresRespuesta> EjecutarAsync(Guid idCompania, CancellationToken cancellationToken = default);
}
