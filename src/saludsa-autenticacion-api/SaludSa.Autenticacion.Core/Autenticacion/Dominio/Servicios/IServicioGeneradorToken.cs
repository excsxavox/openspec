namespace SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

/// <summary>
/// Servicio del dominio para generar tokens JWT (access y refresh).
/// </summary>
public interface IServicioGeneradorToken
{
    /// <summary>
    /// Genera un access token JWT con los claims del usuario.
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="correo">Correo del usuario</param>
    /// <param name="tipoUsuario">Tipo de usuario (Interno/Externo)</param>
    /// <param name="idCompania">ID del tenant (IdTenant de CompaniaNegocio) que se incluirá en el claim id_compania (opcional)</param>
    /// <param name="nombreCompleto">Nombre completo del usuario (opcional)</param>
    /// <param name="idSesion">ID de la sesión (opcional)</param>
    /// <param name="idAffinity">IdAffinity del usuario que se incluirá en el claim id_affinity (opcional)</param>
    /// <returns>Access token JWT firmado</returns>
    string GenerarAccessToken(
        Guid idUsuario,
        string correo,
        string tipoUsuario,
        Guid? idCompania = null,
        string? nombreCompleto = null,
        Guid? idSesion = null,
        int? idAffinity = null);

    /// <summary>
    /// Genera un refresh token único para renovar el access token.
    /// </summary>
    /// <returns>Refresh token único</returns>
    string GenerarRefreshToken();

    /// <summary>
    /// Valida un access token y extrae los claims.
    /// </summary>
    /// <param name="accessToken">Token a validar</param>
    /// <returns>Claims del token si es válido, null si es inválido o expirado</returns>
    IDictionary<string, string>? ValidarAccessToken(string accessToken);

    /// <summary>
    /// Extrae el ID del usuario de un access token sin validar la firma.
    /// Útil cuando solo necesitas el ID para buscar el usuario.
    /// </summary>
    /// <param name="accessToken">Token del cual extraer el ID</param>
    /// <returns>ID del usuario</returns>
    Guid? ExtraerIdUsuario(string accessToken);

    /// <summary>
    /// Extrae el ID del tenant (relación de negocio) de un access token sin validar la firma.
    /// NOTA: Aunque el método se llama ExtraerIdCompania por compatibilidad, el valor devuelto es IdTenant de CompaniaNegocio,
    /// no IdCompania directo de la tabla Companias. El claim id_compania en el token contiene IdTenant.
    /// </summary>
    /// <param name="accessToken">Token del cual extraer el ID del tenant</param>
    /// <returns>IdTenant de CompaniaNegocio si existe en el token, null en caso contrario</returns>
    Guid? ExtraerIdCompania(string accessToken);
}
