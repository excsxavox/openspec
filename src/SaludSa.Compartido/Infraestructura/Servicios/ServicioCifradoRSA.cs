using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.Compartido.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de cifrado RSA usando claves almacenadas en Azure Key Vault
/// </summary>
public class ServicioCifradoRSA : IServicioCifradoRSA
{
    private readonly IServicioKeyVault _keyVault;
    private readonly IConfiguration _configuration;
    private readonly IMemoryCache _cache;
    private readonly ILogger<ServicioCifradoRSA> _logger;
    private readonly OpcionesCifradoRSA _opciones;
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    private const string CACHE_KEY_RSA = "RSA_Instance";
    private const string CACHE_KEY_PUBLIC = "RSA_PublicKey";

    public ServicioCifradoRSA(
        IServicioKeyVault keyVault,
        IConfiguration configuration,
        IMemoryCache cache,
        ILogger<ServicioCifradoRSA> logger,
        IOptions<OpcionesCifradoRSA> opciones)
    {
        _keyVault = keyVault ?? throw new ArgumentNullException(nameof(keyVault));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _opciones = opciones?.Value ?? throw new ArgumentNullException(nameof(opciones));
    }

    /// <inheritdoc />
    public async Task<string> CifrarAsync(string textoPlano)
    {
        if (string.IsNullOrWhiteSpace(textoPlano))
        {
            throw new ArgumentException("El texto plano no puede ser nulo o vacío", nameof(textoPlano));
        }

        try
        {
            var clavePublica = await ObtenerClavePublicaAsync();
            using var rsa = RSA.Create();
            rsa.ImportFromPem(clavePublica);

            var bytesPlano = Encoding.UTF8.GetBytes(textoPlano);
            var bytesCifrados = rsa.Encrypt(bytesPlano, RSAEncryptionPadding.OaepSHA256);

            _logger.LogDebug("Texto cifrado exitosamente con RSA");
            return Convert.ToBase64String(bytesCifrados);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cifrar texto con RSA");
            throw new InvalidOperationException("Error al cifrar texto con RSA", ex);
        }
    }

    /// <inheritdoc />
    public async Task<string> DescifrarAsync(string textoCifrado)
    {
        if (string.IsNullOrWhiteSpace(textoCifrado))
        {
            throw new ArgumentException("El texto cifrado no puede ser nulo o vacío", nameof(textoCifrado));
        }

        try
        {
            var rsa = await ObtenerRSAInstanceAsync();

            var bytesCifrados = Convert.FromBase64String(textoCifrado);
            var bytesDescifrados = rsa.Decrypt(bytesCifrados, RSAEncryptionPadding.OaepSHA256);

            _logger.LogDebug("Texto descifrado exitosamente con RSA");
            return Encoding.UTF8.GetString(bytesDescifrados);
        }
        catch (FormatException ex)
        {
            _logger.LogError(ex, "Error al descifrar: formato Base64 inválido");
            throw new ArgumentException("El texto cifrado no tiene un formato Base64 válido", nameof(textoCifrado), ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al descifrar texto con RSA");
            throw new InvalidOperationException("Error al descifrar texto con RSA", ex);
        }
    }

    /// <inheritdoc />
    public async Task<string> ObtenerClavePublicaAsync()
    {
        // Verificar caché
        if (_cache.TryGetValue(CACHE_KEY_PUBLIC, out string? cachedPublic) && !string.IsNullOrEmpty(cachedPublic))
        {
            _logger.LogDebug("Clave pública obtenida desde caché");
            return cachedPublic;
        }

        var nombreSecreto = _configuration["KeyVault:RSA:PublicKeySecret"]
            ?? throw new InvalidOperationException(
                "KeyVault:RSA:PublicKeySecret no está configurado en appsettings.json");

        try
        {
            _logger.LogInformation("Cargando clave pública RSA desde Key Vault: {NombreSecreto}", nombreSecreto);

            var clavePublica = await _keyVault.ObtenerSecretoAsync(nombreSecreto);

            if (string.IsNullOrWhiteSpace(clavePublica))
            {
                throw new InvalidOperationException($"La clave pública obtenida de Key Vault está vacía");
            }

            // Almacenar en caché
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromSeconds(_opciones.TiempoCacheClavesSegundos));
            _cache.Set(CACHE_KEY_PUBLIC, clavePublica, cacheOptions);

            _logger.LogInformation("Clave pública RSA cargada exitosamente desde Key Vault");
            return clavePublica;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener clave pública desde Key Vault");
            throw;
        }
    }

    /// <inheritdoc />
    public Task<bool> ValidarTextoCifradoAsync(string textoCifrado)
    {
        if (string.IsNullOrWhiteSpace(textoCifrado))
        {
            return Task.FromResult(false);
        }

        try
        {
            // Validar que es Base64 válido
            Convert.FromBase64String(textoCifrado);
            return Task.FromResult(true);
        }
        catch
        {
            return Task.FromResult(false);
        }
    }

    /// <summary>
    /// Obtiene la instancia RSA con la clave privada cargada desde Key Vault
    /// Usa caché para evitar múltiples llamadas a Key Vault
    /// </summary>
    private async Task<RSA> ObtenerRSAInstanceAsync()
    {
        // Verificar caché
        if (_cache.TryGetValue(CACHE_KEY_RSA, out RSA? cachedRsa) && cachedRsa != null)
        {
            _logger.LogDebug("Instancia RSA obtenida desde caché");
            return cachedRsa;
        }

        await _semaphore.WaitAsync();
        try
        {
            // Double-check después del lock
            if (_cache.TryGetValue(CACHE_KEY_RSA, out cachedRsa) && cachedRsa != null)
            {
                return cachedRsa;
            }

            // Cargar desde Key Vault
            var nombreSecreto = _configuration["KeyVault:RSA:PrivateKeySecret"]
                ?? throw new InvalidOperationException(
                    "KeyVault:RSA:PrivateKeySecret no está configurado en appsettings.json");

            _logger.LogInformation("Cargando clave privada RSA desde Key Vault: {NombreSecreto}", nombreSecreto);

            var clavePrivadaPem = await ObtenerClavePrivadaConReintentosAsync(nombreSecreto);

            if (string.IsNullOrWhiteSpace(clavePrivadaPem))
            {
                throw new InvalidOperationException($"La clave privada obtenida de Key Vault está vacía");
            }

            // Parsear y cargar RSA
            var rsa = RSA.Create();
            rsa.ImportFromPem(clavePrivadaPem);

            // Almacenar en caché
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromSeconds(_opciones.TiempoCacheClavesSegundos));
            _cache.Set(CACHE_KEY_RSA, rsa, cacheOptions);

            _logger.LogInformation("Clave privada RSA cargada exitosamente desde Key Vault");
            return rsa;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <summary>
    /// Obtiene la clave privada desde Key Vault con reintentos
    /// </summary>
    private async Task<string> ObtenerClavePrivadaConReintentosAsync(string nombreSecreto)
    {
        var intentos = 0;
        Exception? ultimaExcepcion = null;

        while (intentos < _opciones.ReintentosObtenerClave)
        {
            try
            {
                return await _keyVault.ObtenerSecretoAsync(nombreSecreto);
            }
            catch (Exception ex)
            {
                intentos++;
                ultimaExcepcion = ex;

                if (intentos < _opciones.ReintentosObtenerClave)
                {
                    var delay = TimeSpan.FromSeconds(Math.Pow(2, intentos)); // Backoff exponencial
                    _logger.LogWarning(ex,
                        "Error al obtener clave privada (intento {Intento}/{Reintentos}). Reintentando en {Delay}ms...",
                        intentos, _opciones.ReintentosObtenerClave, delay.TotalMilliseconds);
                    await Task.Delay(delay);
                }
            }
        }

        _logger.LogError(ultimaExcepcion,
            "Error al obtener clave privada después de {Reintentos} intentos",
            _opciones.ReintentosObtenerClave);
        throw new InvalidOperationException(
            $"No se pudo obtener la clave privada después de {_opciones.ReintentosObtenerClave} intentos",
            ultimaExcepcion);
    }
}
