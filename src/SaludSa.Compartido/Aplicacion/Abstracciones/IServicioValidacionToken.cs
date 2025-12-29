using System.Security.Claims;

namespace SaludSa.Compartido.Aplicacion.Abstracciones;

/// <summary>
/// Puerto (interfaz) para validar tokens JWT encriptados (JWE).
/// Define el contrato que debe implementar cualquier servicio de validación de tokens.
/// </summary>
public interface IServicioValidacionToken
{
    /// <summary>
    /// Valida un token JWT encriptado y retorna el ClaimsPrincipal si es válido.
    /// </summary>
    /// <param name="token">Token JWT encriptado (JWE) a validar</param>
    /// <returns>ClaimsPrincipal con los claims del usuario si el token es válido, null en caso contrario</returns>
    ClaimsPrincipal? ValidarToken(string token);
}

