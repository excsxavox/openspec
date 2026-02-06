namespace SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;

/// <summary>
/// Parámetros para construir una URL de autorización OAuth
/// </summary>
public sealed class ParametrosUrlOAuth
{
    /// <summary>
    /// URL base del endpoint de autorización
    /// </summary>
    public required string BaseUrl { get; init; }

    /// <summary>
    /// ID del cliente OAuth
    /// </summary>
    public required string ClientId { get; init; }

    /// <summary>
    /// URI de redirección
    /// </summary>
    public required string RedirectUri { get; init; }

    /// <summary>
    /// Alcance de la solicitud OAuth
    /// </summary>
    public required string Scope { get; init; }

    /// <summary>
    /// State único para protección CSRF
    /// </summary>
    public required string State { get; init; }

    /// <summary>
    /// Nonce para prevenir replay attacks
    /// </summary>
    public required string Nonce { get; init; }

    /// <summary>
    /// Tipo de prompt (select_account, login, etc.)
    /// </summary>
    public required string Prompt { get; init; }

    /// <summary>
    /// Modo de respuesta (query, fragment, etc.) - opcional
    /// </summary>
    public string? ResponseMode { get; init; }

    /// <summary>
    /// Code challenge para PKCE (opcional)
    /// </summary>
    public string? CodeChallenge { get; init; }

    /// <summary>
    /// Correo electrónico para prellenar el campo de login (opcional)
    /// </summary>
    public string? LoginHint { get; init; }
}
