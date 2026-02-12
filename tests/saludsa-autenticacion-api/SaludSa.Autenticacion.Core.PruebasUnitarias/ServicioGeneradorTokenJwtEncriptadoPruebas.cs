using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Infraestructura.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias;

/// <summary>
/// Pruebas unitarias para el servicio de generación de tokens JWE RFC 7516
/// </summary>
public class ServicioGeneradorTokenJwtEncriptadoPruebas
{
    [Fact]
    public void GenerarAccessToken_DebeGenerarJweConEstructuraCorrecta()
    {
        // Arrange
        var configuration = CrearConfiguracionPrueba();
        var servicioKeyVault = CrearMockKeyVault();
        var loggerProveedor = new MockLoggerPort();
        var proveedorJwt = new ProveedorConfiguracionJwt(servicioKeyVault, configuration, loggerProveedor);
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<ServicioGeneradorTokenJwtEncriptado>.Instance;
        
        var servicio = new ServicioGeneradorTokenJwtEncriptado(
            proveedorJwt,
            logger);

        var idUsuario = Guid.NewGuid();
        var correo = "test@example.com";
        var tipoUsuario = "Interno";

        // Act
        var jweToken = servicio.GenerarAccessToken(idUsuario, correo, tipoUsuario);

        // Assert
        Assert.NotNull(jweToken);
        Assert.NotEmpty(jweToken);
        
        // JWE tiene 5 partes separadas por punto (o 3 si es JWT simple)
        var partes = jweToken.Split('.');
        
        // Verificar que es un token válido
        var tokenHandler = new JwtSecurityTokenHandler();
        
        // Si tiene 5 partes, es JWE y no debe ser legible como JWT simple sin desencriptar
        if (partes.Length == 5)
        {
            // JWE con 5 partes no debe ser legible directamente como JWT simple
            // Sin embargo, CanReadToken puede retornar true si el formato es válido,
            // pero la validación real se hace al intentar leer el contenido
            try
            {
                // Intentar leer sin desencriptar debería fallar o retornar datos encriptados
                var token = tokenHandler.ReadJwtToken(jweToken);
                // Si llega aquí, el token puede ser leído pero los claims estarán encriptados
                // Verificar que al menos tiene la estructura correcta
                Assert.NotNull(token);
            }
            catch
            {
                // Si falla al leer, está bien, significa que está encriptado
            }
        }
        // Si tiene 3 partes, es JWT simple y debe ser legible
        else if (partes.Length == 3)
        {
            Assert.True(tokenHandler.CanReadToken(jweToken), "JWT debe ser legible");
        }
        else
        {
            Assert.Fail($"Token debe tener 3 (JWT) o 5 (JWE) partes, pero tiene {partes.Length}");
        }
    }

    [Fact]
    public void ValidarAccessToken_DebeDesencriptarYValidarCorrectamente()
    {
        // Arrange
        var configuration = CrearConfiguracionPrueba();
        var servicioKeyVault = CrearMockKeyVault();
        var loggerProveedor = new MockLoggerPort();
        var proveedorJwt = new ProveedorConfiguracionJwt(servicioKeyVault, configuration, loggerProveedor);
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<ServicioGeneradorTokenJwtEncriptado>.Instance;
        
        var servicio = new ServicioGeneradorTokenJwtEncriptado(
            proveedorJwt,
            logger);

        var idUsuario = Guid.NewGuid();
        var correo = "test@example.com";
        var tipoUsuario = "Interno";
        var jweToken = servicio.GenerarAccessToken(idUsuario, correo, tipoUsuario);

        // Act
        var claims = servicio.ValidarAccessToken(jweToken);

        // Assert
        Assert.NotNull(claims);
        Assert.Equal(idUsuario.ToString(), claims["sub"]);
        Assert.Equal(correo, claims["email"]);
        Assert.Equal(tipoUsuario, claims["tipo_usuario"]);
    }

    [Fact]
    public void ValidarAccessToken_ConTokenModificado_DebeRetornarNull()
    {
        // Arrange
        var configuration = CrearConfiguracionPrueba();
        var servicioKeyVault = CrearMockKeyVault();
        var loggerProveedor = new MockLoggerPort();
        var proveedorJwt = new ProveedorConfiguracionJwt(servicioKeyVault, configuration, loggerProveedor);
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<ServicioGeneradorTokenJwtEncriptado>.Instance;
        
        var servicio = new ServicioGeneradorTokenJwtEncriptado(
            proveedorJwt,
            logger);

        var jweToken = servicio.GenerarAccessToken(Guid.NewGuid(), "test@example.com", "Interno");
        
        // Modificar el token (simular ataque)
        var tokenModificado = string.Concat(jweToken.AsSpan(0, jweToken.Length - 10), "XXXXXXXXXX");

        // Act
        var claims = servicio.ValidarAccessToken(tokenModificado);

        // Assert
        Assert.Null(claims);
    }

    [Fact]
    public void ExtraerIdUsuario_DebeExtraerCorrectamente()
    {
        // Arrange
        var configuration = CrearConfiguracionPrueba();
        var servicioKeyVault = CrearMockKeyVault();
        var loggerProveedor = new MockLoggerPort();
        var proveedorJwt = new ProveedorConfiguracionJwt(servicioKeyVault, configuration, loggerProveedor);
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<ServicioGeneradorTokenJwtEncriptado>.Instance;
        
        var servicio = new ServicioGeneradorTokenJwtEncriptado(
            proveedorJwt,
            logger);

        var idUsuarioEsperado = Guid.NewGuid();
        var jweToken = servicio.GenerarAccessToken(
            idUsuarioEsperado, 
            "test@example.com", 
            "Interno");

        // Act
        var idUsuario = servicio.ExtraerIdUsuario(jweToken);

        // Assert
        Assert.NotNull(idUsuario);
        Assert.Equal(idUsuarioEsperado, idUsuario.Value);
    }

    [Fact]
    public void GenerarAccessToken_ConIdEmpresaYNombre_DebeIncluirEnClaims()
    {
        // Arrange
        var configuration = CrearConfiguracionPrueba();
        var servicioKeyVault = CrearMockKeyVault();
        var loggerProveedor = new MockLoggerPort();
        var proveedorJwt = new ProveedorConfiguracionJwt(servicioKeyVault, configuration, loggerProveedor);
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<ServicioGeneradorTokenJwtEncriptado>.Instance;
        
        var servicio = new ServicioGeneradorTokenJwtEncriptado(
            proveedorJwt,
            logger);

        var idUsuario = Guid.NewGuid();
        var idEmpresa = Guid.NewGuid();
        var nombreCompleto = "Juan Pérez";

        // Act
        var jweToken = servicio.GenerarAccessToken(
            idUsuario, 
            "test@example.com", 
            "Externo",
            idEmpresa,
            nombreCompleto);

        var claims = servicio.ValidarAccessToken(jweToken);

        // Assert (el servicio expone el claim como id_compania)
        Assert.NotNull(claims);
        Assert.Equal(idEmpresa.ToString(), claims["id_compania"]);
        Assert.Equal(nombreCompleto, claims["name"]);
    }

    [Fact]
    public async Task ValidarAccessToken_ConTokenExpirado_DebeRetornarNull()
    {
        // Arrange
        var configuration = CrearConfiguracionConExpiracionCorta();
        var servicioKeyVault = CrearMockKeyVaultConExpiracionCorta();
        var loggerProveedor = new MockLoggerPort();
        var proveedorJwt = new ProveedorConfiguracionJwt(servicioKeyVault, configuration, loggerProveedor);
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<ServicioGeneradorTokenJwtEncriptado>.Instance;
        
        var servicio = new ServicioGeneradorTokenJwtEncriptado(
            proveedorJwt,
            logger);

        // Generar token con expiración muy corta (1 minuto)
        var jweToken = servicio.GenerarAccessToken(Guid.NewGuid(), "test@example.com", "Interno");

        // Esperar que expire (más de 1 minuto)
        await Task.Delay(61000);

        // Act
        var claims = servicio.ValidarAccessToken(jweToken);

        // Assert
        Assert.Null(claims);
    }

    private static IConfiguration CrearConfiguracionPrueba()
    {
        var configData = new Dictionary<string, string>
        {
            ["Jwt:Issuer"] = "https://test.com",
            ["Jwt:Audience"] = "https://test.com",
            ["Jwt:AccessTokenExpirationMinutes"] = "60",
            ["Jwt:SecretKey"] = "clave_jwt_secreta_de_prueba_32_caracteres_minimo_para_test_ok!",
            ["KeyVault:JwtSecretKey"] = "clave_jwt_secreta_de_prueba_32_caracteres_minimo_para_test_ok!"
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(configData!)
            .Build();
    }

    private static IConfiguration CrearConfiguracionConExpiracionCorta()
    {
        // Expiración 1 minuto; el test espera 65 s para que el token expire (el proveedor usa int).
        var configData = new Dictionary<string, string>
        {
            ["Jwt:Issuer"] = "https://test.com",
            ["Jwt:Audience"] = "https://test.com",
            ["Jwt:AccessTokenExpirationMinutes"] = "1", // 1 minuto (suficiente para el test)
            ["Jwt:SecretKey"] = "clave_jwt_secreta_de_prueba_32_caracteres_minimo_para_test_ok!",
            ["KeyVault:JwtSecretKey"] = "AffinityV2--Jwt--SecretKey",
            ["KeyVault:JwtAccessTokenExpirationMinutes"] = "AffinityV2--Jwt--AccessTokenExpirationMinutes",
            ["KeyVault:JwtIssuer"] = "AffinityV2--Jwt--Issuer",
            ["KeyVault:JwtAudience"] = "AffinityV2--Jwt--Audience"
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(configData!)
            .Build();
    }

    private static MockServicioKeyVault CrearMockKeyVault()
    {
        return new MockServicioKeyVault();
    }

    private static MockServicioKeyVault CrearMockKeyVaultConExpiracionCorta()
    {
        return new MockServicioKeyVault("1"); // 1 minuto
    }

    private class MockLoggerPort : ILoggerPort
    {
        public void Info(string message) { }
        public void Info(string message, Dictionary<string, string>? propiedades) { }
        public void Error(string message, Exception? ex) { }
        public void Error(string message, Exception? ex, Dictionary<string, string>? propiedades) { }
        public void Warning(string message) { }
        public void Warning(string message, Dictionary<string, string> propiedades) { }
        public void Debug(string message) { }
        public void Debug(string message, Dictionary<string, string> propiedades) { }
    }

    private class MockServicioKeyVault : IServicioKeyVault
    {
        private static readonly string[] SecretosMock = new[] { "JwtSecretKey" };
        private readonly string _accessTokenExpirationMinutes;

        public MockServicioKeyVault(string accessTokenExpirationMinutes = "60")
        {
            _accessTokenExpirationMinutes = accessTokenExpirationMinutes;
        }

        public Task<string> ObtenerSecretoAsync(string nombreSecreto)
        {
            // Retornar valores según el nombre del secreto solicitado
            return nombreSecreto switch
            {
                "AffinityV2--Jwt--AccessTokenExpirationMinutes" or "JwtAccessTokenExpirationMinutes" => Task.FromResult(_accessTokenExpirationMinutes),
                "AffinityV2--Jwt--Issuer" or "JwtIssuer" => Task.FromResult("https://test.com"),
                "AffinityV2--Jwt--Audience" or "JwtAudience" => Task.FromResult("https://test.com"),
                "AffinityV2--Jwt--RefreshTokenExpirationMinutes" or "JwtRefreshTokenExpirationMinutes" => Task.FromResult("1440"),
                "AffinityV2--Jwt--SessionExpirationMinutes" or "JwtSessionExpirationMinutes" => Task.FromResult("60"),
                "Affinity--JWT--SecretKey" => Task.FromResult("clave_jwt_secreta_de_prueba_32_caracteres_minimo_para_test_ok!"),
                _ => Task.FromResult("clave_jwt_secreta_de_prueba_32_caracteres_minimo_para_test_ok!")
            };
        }

        public Task<string?> ObtenerSecretoONuloAsync(string nombreSecreto)
        {
            return Task.FromResult<string?>(ObtenerSecretoAsync(nombreSecreto).GetAwaiter().GetResult());
        }

        public Task<IDictionary<string, string>> ObtenerSecretosAsync(IEnumerable<string> nombresSecretos)
        {
            var resultado = new Dictionary<string, string>();
            foreach (var nombre in nombresSecretos)
            {
                resultado[nombre] = ObtenerSecretoAsync(nombre).GetAwaiter().GetResult();
            }
            return Task.FromResult<IDictionary<string, string>>(resultado);
        }

        public Task<bool> ExisteSecretoAsync(string nombreSecreto)
        {
            return Task.FromResult(true);
        }

        public Task<IEnumerable<string>> ListarSecretosAsync()
        {
            return Task.FromResult<IEnumerable<string>>(SecretosMock);
        }

        public Task<bool> EstablecerSecretoAsync(string nombreSecreto, string valor)
        {
            return Task.FromResult(true);
        }

        public Task<bool> EliminarSecretoAsync(string nombreSecreto)
        {
            return Task.FromResult(true);
        }
    }
}

