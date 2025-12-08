namespace SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Servicios;

/// <summary>
/// Servicio para construir URLs de OAuth según el tipo de usuario
/// </summary>
public interface IConstruitorUrlOAuthServicio
{
    /// <summary>
    /// Construye la URL de autorización OAuth
    /// </summary>
    /// <param name="tipoUsuario">1=INTERNO (Entra ID), 2=EXTERNO (B2C)</param>
    /// <param name="state">State único para CSRF protection</param>
    /// <param name="nonce">Nonce para prevenir replay attacks</param>
    /// <returns>URL completa de autorización</returns>
    string ConstruirUrl(int tipoUsuario, string state, string nonce);
}
