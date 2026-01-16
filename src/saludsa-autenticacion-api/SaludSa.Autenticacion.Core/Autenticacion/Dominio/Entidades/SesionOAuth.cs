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
        RedirectUri = string.Empty;
    }

    public SesionOAuth(DatosSesionOAuth datos)
    {
        if (datos == null)
            throw new ArgumentNullException(nameof(datos));

        datos.Validar();

        State = datos.State;
        Nonce = datos.Nonce;
        IdUsuario = datos.IdUsuario;
        Tipo = datos.Tipo;
        IdCompania = datos.IdCompania;
        RedirectUri = datos.RedirectUri;
        CodeVerifier = datos.CodeVerifier;
        Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        TtlSegundos = datos.TtlSegundos;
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

public class DatosSesionOAuth
{
    public required string State { get; init; }
    public required string Nonce { get; init; }
    public required Guid IdUsuario { get; init; }
    public required int Tipo { get; init; }
    public required Guid IdCompania { get; init; }
    public required string RedirectUri { get; init; }
    public int TtlSegundos { get; init; } = 300;
    public string? CodeVerifier { get; init; }

    public void Validar()
    {
        if (string.IsNullOrWhiteSpace(State))
            throw new ArgumentException("El state es requerido", nameof(State));

        if (string.IsNullOrWhiteSpace(Nonce))
            throw new ArgumentException("El nonce es requerido", nameof(Nonce));

        if (string.IsNullOrWhiteSpace(RedirectUri))
            throw new ArgumentException("La URI de redirección es requerida", nameof(RedirectUri));
    }
}
