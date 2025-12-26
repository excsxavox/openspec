namespace SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;

/// <summary>
/// Entidad que representa una sesión OAuth en Redis
/// </summary>
public class SesionOAuth
{
    /// <summary>
    /// State único generado para la sesión
    /// </summary>
    public string State { get; private set; }

    /// <summary>
    /// Nonce para prevenir ataques de replay
    /// </summary>
    public string Nonce { get; private set; }

    /// <summary>
    /// Hash del correo del usuario
    /// </summary>
    public string HashCorreo { get; private set; }

    /// <summary>
    /// ID del usuario
    /// </summary>
    public Guid IdUsuario { get; private set; }

    /// <summary>
    /// Tipo de usuario (1=INTERNO, 2=EXTERNO)
    /// </summary>
    public int Tipo { get; private set; }

    /// <summary>
    /// ID de compañía del usuario
    /// </summary>
    public Guid IdCompania { get; private set; }

    /// <summary>
    /// Timestamp de creación (Unix)
    /// </summary>
    public long Timestamp { get; private set; }

    /// <summary>
    /// TTL en segundos (default: 300 = 5 minutos)
    /// </summary>
    public int TtlSegundos { get; private set; }

    /// <summary>
    /// Indica si es autenticación interna (Entra ID) o externa (B2C)
    /// </summary>
    public bool EsInterno => Tipo == 1;

    /// <summary>
    /// URI de redirección para el callback OAuth
    /// </summary>
    public string RedirectUri { get; private set; }

    /// <summary>
    /// Code Verifier para PKCE (Proof Key for Code Exchange)
    /// </summary>
    public string? CodeVerifier { get; private set; }

    private SesionOAuth()
    {
        State = string.Empty;
        Nonce = string.Empty;
        HashCorreo = string.Empty;
        RedirectUri = string.Empty;
    }

    public SesionOAuth(
        string state,
        string nonce,
        string hashCorreo,
        Guid idUsuario,
        int tipo,
        Guid idCompania,
        string redirectUri,
        int ttlSegundos = 300,
        string? codeVerifier = null)
    {
        if (string.IsNullOrWhiteSpace(state))
            throw new ArgumentException("El state es requerido", nameof(state));

        if (string.IsNullOrWhiteSpace(nonce))
            throw new ArgumentException("El nonce es requerido", nameof(nonce));

        if (string.IsNullOrWhiteSpace(hashCorreo))
            throw new ArgumentException("El hash del correo es requerido", nameof(hashCorreo));

        if (string.IsNullOrWhiteSpace(redirectUri))
            throw new ArgumentException("La URI de redirección es requerida", nameof(redirectUri));

        State = state;
        Nonce = nonce;
        HashCorreo = hashCorreo;
        IdUsuario = idUsuario;
        Tipo = tipo;
        IdCompania = idCompania;
        RedirectUri = redirectUri;
        CodeVerifier = codeVerifier;
        Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        TtlSegundos = ttlSegundos;
    }

    /// <summary>
    /// Verifica si la sesión ha expirado
    /// </summary>
    public bool EstaExpirada()
    {
        var tiempoTranscurrido = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - Timestamp;
        return tiempoTranscurrido > TtlSegundos;
    }
}
