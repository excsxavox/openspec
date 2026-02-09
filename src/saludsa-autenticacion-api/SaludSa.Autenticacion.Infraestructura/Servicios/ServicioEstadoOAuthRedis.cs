using StackExchange.Redis;
using System.Text.Json;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;
using Microsoft.Extensions.Logging;
using System.Diagnostics.CodeAnalysis;

namespace SaludSa.Autenticacion.Infraestructura.Servicios;

/// <summary>
/// Servicio para gestionar estado OAuth en Redis
/// </summary>
public class ServicioEstadoOAuthRedis : IServicioEstadoOAuth
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IServicioEncriptacion _servicioEncriptacion;
    private readonly ILogger<ServicioEstadoOAuthRedis> _logger;
    private const string PREFIJO_CLAVE = "oauth_state:";
    private const string PREFIJO_REFRESH_TOKEN = "refresh_token:";

    public ServicioEstadoOAuthRedis(
        IConnectionMultiplexer redis,
        IServicioEncriptacion servicioEncriptacion,
        ILogger<ServicioEstadoOAuthRedis> logger)
    {
        _redis = redis;
        _servicioEncriptacion = servicioEncriptacion;
        _logger = logger;
    }

    public async Task GuardarSesionAsync(SesionOAuth sesion, CancellationToken cancellationToken = default)
    {
        try
        {
            var db = _redis.GetDatabase();
            var clave = $"{PREFIJO_CLAVE}{sesion.State}";

            // Serializar sesión a JSON
            var json = JsonSerializer.Serialize(new
            {
                sesion.State,
                sesion.Nonce,
                sesion.IdUsuario,
                sesion.Tipo,
                sesion.IdCompania,
                sesion.RedirectUri,
                sesion.CodeVerifier,
                sesion.Correo,
                sesion.Timestamp,
                sesion.TtlSegundos
            });

            // Guardar en Redis con TTL
            await db.StringSetAsync(clave, json, TimeSpan.FromSeconds(sesion.TtlSegundos));

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var state = sesion.State;
                var ttl = sesion.TtlSegundos;
                _logger.LogInformation("Sesión OAuth guardada en Redis con state: {State}, TTL: {TTL}s", state, ttl);
            }
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al guardar sesión OAuth en Redis: {Mensaje}", mensaje);
            }
            throw new InvalidOperationException("Error al guardar sesión OAuth en Redis", ex);
        }
    }

    public async Task<SesionOAuth?> ObtenerSesionAsync(string state, CancellationToken cancellationToken = default)
    {
        try
        {
            var db = _redis.GetDatabase();
            var clave = $"{PREFIJO_CLAVE}{state}";

            var json = await db.StringGetAsync(clave);

            if (json.IsNullOrEmpty)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("Sesión OAuth no encontrada en Redis para state: {State}", state);
                }
                return null;
            }

            var datos = JsonSerializer.Deserialize<SesionOAuthJson>((string)json!);

            if (datos == null)
            {
                _logger.LogError("Error al deserializar sesión OAuth desde Redis");
                return null;
            }

            var sesion = new SesionOAuth(new DatosSesionOAuth
            {
                State = datos.State,
                Nonce = datos.Nonce,
                IdUsuario = datos.IdUsuario,
                Tipo = datos.Tipo,
                IdCompania = datos.IdCompania,
                RedirectUri = datos.RedirectUri,
                TtlSegundos = datos.TtlSegundos,
                CodeVerifier = datos.CodeVerifier,
                Correo = datos.Correo
            });

            if (sesion.EstaExpirada())
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("Sesión OAuth expirada para state: {State}", state);
                }
                await EliminarSesionAsync(state, cancellationToken);
                return null;
            }

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Sesión OAuth obtenida desde Redis: {State}", state);
            }
            return sesion;
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener sesión OAuth desde Redis: {Mensaje}", mensaje);
            }
            throw new InvalidOperationException("Error al obtener sesión OAuth desde Redis", ex);
        }
    }

    public async Task EliminarSesionAsync(string state, CancellationToken cancellationToken = default)
    {
        try
        {
            var db = _redis.GetDatabase();
            var clave = $"{PREFIJO_CLAVE}{state}";

            await db.KeyDeleteAsync(clave);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Sesión OAuth eliminada de Redis: {State}", state);
            }
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al eliminar sesión OAuth de Redis: {Mensaje}", mensaje);
            }
            throw new InvalidOperationException("Error al eliminar sesión OAuth de Redis", ex);
        }
    }

    public (string State, string Nonce, string CodeVerifier, string CodeChallenge) GenerarParametrosOAuth()
    {
        var state = _servicioEncriptacion.GenerarTokenSeguro(32);
        var nonce = _servicioEncriptacion.GenerarTokenSeguro(32);
        
        // Generar code_verifier para PKCE (43-128 caracteres)
        var codeVerifier = _servicioEncriptacion.GenerarTokenSeguro(64); // 64 bytes = ~86 caracteres en base64url
        
        // Generar code_challenge = BASE64URL(SHA256(code_verifier))
        var codeChallenge = GenerarCodeChallenge(codeVerifier);

        return (state, nonce, codeVerifier, codeChallenge);
    }

    private static string GenerarCodeChallenge(string codeVerifier)
    {
        var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(codeVerifier));
        // Convertir a base64url (reemplazar caracteres especiales)
        var base64 = Convert.ToBase64String(hash);
        return base64.Replace('+', '-').Replace('/', '_').Replace("=", "");
    }

    public async Task<SesionOAuth?> ObtenerYEliminarEstadoAsync(string state, CancellationToken cancellationToken = default)
    {
        try
        {
            var sesion = await ObtenerSesionAsync(state, cancellationToken);
            if (sesion != null)
            {
                await EliminarSesionAsync(state, cancellationToken);
            }
            return sesion;
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener y eliminar estado OAuth: {Mensaje}", mensaje);
            }
            throw new InvalidOperationException("Error al obtener y eliminar estado OAuth", ex);
        }
    }

    public async Task GuardarRefreshTokenAsync(string refreshToken, Guid idUsuario, TimeSpan expiracion, CancellationToken cancellationToken = default)
    {
        try
        {
            var db = _redis.GetDatabase();
            var clave = $"{PREFIJO_REFRESH_TOKEN}{refreshToken}";

            await db.StringSetAsync(clave, idUsuario.ToString(), expiracion);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var ttl = expiracion;
                _logger.LogInformation("Refresh token guardado en Redis para usuario: {IdUsuario}, TTL: {TTL}", idUsuario, ttl);
            }
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al guardar refresh token en Redis: {Mensaje}", mensaje);
            }
            throw new InvalidOperationException("Error al guardar refresh token en Redis", ex);
        }
    }

    public async Task<Guid?> ObtenerYEliminarRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        try
        {
            var db = _redis.GetDatabase();
            var clave = $"{PREFIJO_REFRESH_TOKEN}{refreshToken}";

            var idUsuarioStr = await db.StringGetAsync(clave);

            if (idUsuarioStr.IsNullOrEmpty)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("Refresh token no encontrado en Redis: {RefreshToken}", refreshToken);
                }
                return null;
            }

            await db.KeyDeleteAsync(clave);

            if (Guid.TryParse((string)idUsuarioStr!, out var idUsuario))
            {
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Refresh token validado y eliminado para usuario: {IdUsuario}", idUsuario);
                }
                return idUsuario;
            }

            _logger.LogError("Error al parsear ID de usuario desde refresh token");
            return null;
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener y eliminar refresh token: {Mensaje}", mensaje);
            }
            throw new InvalidOperationException("Error al obtener y eliminar refresh token", ex);
        }
    }

    public async Task InvalidarRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        try
        {
            var db = _redis.GetDatabase();
            var clave = $"{PREFIJO_REFRESH_TOKEN}{refreshToken}";

            await db.KeyDeleteAsync(clave);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Refresh token invalidado: {RefreshToken}", refreshToken);
            }
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al invalidar refresh token: {Mensaje}", mensaje);
            }
            throw new InvalidOperationException("Error al invalidar refresh token", ex);
        }
    }

    // Clase auxiliar para deserialización JSON desde Redis
    // Nota: Los setters públicos son necesarios para JsonSerializer.Deserialize
    // SonarQube puede marcar estos setters como "no usados" pero son requeridos por el deserializador
    private sealed class SesionOAuthJson
    {
        public string State { get; set; } = string.Empty;
        public string Nonce { get; set; } = string.Empty;
        [SuppressMessage(
            "Major Code Smell",
            "S1144:Unused private types or members should be removed",
            Justification = "Propiedad usada por JsonSerializer.Deserialize al reconstruir la sesión desde Redis.")]
        [SuppressMessage(
            "Major Code Smell",
            "S3459:Unassigned members should be removed",
            Justification = "Se asigna mediante deserialización JSON al leer la sesión desde Redis.")]
        public Guid IdUsuario { get; set; }
        [SuppressMessage(
            "Major Code Smell",
            "S1144:Unused private types or members should be removed",
            Justification = "Propiedad usada por JsonSerializer.Deserialize al reconstruir la sesión desde Redis.")]
        [SuppressMessage(
            "Major Code Smell",
            "S3459:Unassigned members should be removed",
            Justification = "Se asigna mediante deserialización JSON al leer la sesión desde Redis.")]
        public int Tipo { get; set; }
        [SuppressMessage(
            "Major Code Smell",
            "S1144:Unused private types or members should be removed",
            Justification = "Propiedad usada por JsonSerializer.Deserialize al reconstruir la sesión desde Redis.")]
        [SuppressMessage(
            "Major Code Smell",
            "S3459:Unassigned members should be removed",
            Justification = "Se asigna mediante deserialización JSON al leer la sesión desde Redis.")]
        public Guid IdCompania { get; set; }
        public string RedirectUri { get; set; } = string.Empty;
        [SuppressMessage(
            "Major Code Smell",
            "S1144:Unused private types or members should be removed",
            Justification = "Propiedad usada por JsonSerializer.Deserialize al reconstruir la sesión desde Redis.")]
        [SuppressMessage(
            "Major Code Smell",
            "S3459:Unassigned members should be removed",
            Justification = "Se asigna mediante deserialización JSON al leer la sesión desde Redis.")]
        public string? CodeVerifier { get; set; }
        public string Correo { get; set; } = string.Empty;
        [SuppressMessage(
            "Major Code Smell",
            "S1144:Unused private types or members should be removed",
            Justification = "Propiedad usada por JsonSerializer.Deserialize al reconstruir la sesión desde Redis.")]
        [SuppressMessage(
            "Major Code Smell",
            "S3459:Unassigned members should be removed",
            Justification = "Se asigna mediante deserialización JSON al leer la sesión desde Redis.")]
        public long Timestamp { get; set; }
        [SuppressMessage(
            "Major Code Smell",
            "S1144:Unused private types or members should be removed",
            Justification = "Propiedad usada por JsonSerializer.Deserialize al reconstruir la sesión desde Redis.")]
        [SuppressMessage(
            "Major Code Smell",
            "S3459:Unassigned members should be removed",
            Justification = "Se asigna mediante deserialización JSON al leer la sesión desde Redis.")]
        public int TtlSegundos { get; set; }
    }
}
