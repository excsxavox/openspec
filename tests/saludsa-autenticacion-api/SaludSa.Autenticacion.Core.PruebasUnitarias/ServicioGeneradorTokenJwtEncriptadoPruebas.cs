using System.IdentityModel.Tokens.Jwt;
using SaludSa.Autenticacion.Infraestructura.Servicios;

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
        var proveedorJwt = new ProveedorConfiguracionJwt(null!, configuration);
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<ServicioGeneradorTokenJwtEncriptado>.Instance;
        
        var servicio = new ServicioGeneradorTokenJwtEncriptado(
            configuration,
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
        
        // JWE tiene 5 partes separadas por punto
        var partes = jweToken.Split('.');
        Assert.Equal(5, partes.Length);
        
        // Verificar que la primera parte es un header JWE válido
        var tokenHandler = new JwtSecurityTokenHandler();
        Assert.False(tokenHandler.CanReadToken(jweToken), "JWE no debe ser legible como JWT simple");
    }

    [Fact]
    public void ValidarAccessToken_DebeDesencriptarYValidarCorrectamente()
    {
        // Arrange
        var configuration = CrearConfiguracionPrueba();
        var proveedorJwt = new ProveedorConfiguracionJwt(null!, configuration);
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<ServicioGeneradorTokenJwtEncriptado>.Instance;
        
        var servicio = new ServicioGeneradorTokenJwtEncriptado(
            configuration,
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
        var proveedorJwt = new ProveedorConfiguracionJwt(null!, configuration);
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<ServicioGeneradorTokenJwtEncriptado>.Instance;
        
        var servicio = new ServicioGeneradorTokenJwtEncriptado(
            configuration,
            proveedorJwt,
            logger);

        var jweToken = servicio.GenerarAccessToken(Guid.NewGuid(), "test@example.com", "Interno");
        
        // Modificar el token (simular ataque)
        var tokenModificado = jweToken.Substring(0, jweToken.Length - 10) + "XXXXXXXXXX";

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
        var proveedorJwt = new ProveedorConfiguracionJwt(null!, configuration);
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<ServicioGeneradorTokenJwtEncriptado>.Instance;
        
        var servicio = new ServicioGeneradorTokenJwtEncriptado(
            configuration,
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
        var proveedorJwt = new ProveedorConfiguracionJwt(null!, configuration);
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<ServicioGeneradorTokenJwtEncriptado>.Instance;
        
        var servicio = new ServicioGeneradorTokenJwtEncriptado(
            configuration,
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

        // Assert
        Assert.NotNull(claims);
        Assert.Equal(idEmpresa.ToString(), claims["id_empresa"]);
        Assert.Equal(nombreCompleto, claims["name"]);
    }

    [Fact]
    public void ValidarAccessToken_ConTokenExpirado_DebeRetornarNull()
    {
        // Arrange
        var configuration = CrearConfiguracionConExpiracionCorta();
        var proveedorJwt = new ProveedorConfiguracionJwt(null!, configuration);
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<ServicioGeneradorTokenJwtEncriptado>.Instance;
        
        var servicio = new ServicioGeneradorTokenJwtEncriptado(
            configuration,
            proveedorJwt,
            logger);

        var jweToken = servicio.GenerarAccessToken(Guid.NewGuid(), "test@example.com", "Interno");

        // Esperar que expire (configurado a -1 minuto)
        System.Threading.Thread.Sleep(100);

        // Act
        var claims = servicio.ValidarAccessToken(jweToken);

        // Assert
        Assert.Null(claims);
    }

    private Microsoft.Extensions.Configuration.IConfiguration CrearConfiguracionPrueba()
    {
        var configData = new Dictionary<string, string>
        {
            ["Jwt:Issuer"] = "https://test.com",
            ["Jwt:Audience"] = "https://test.com",
            ["Jwt:AccessTokenExpirationMinutes"] = "60",
            ["KeyVault:JwtSecretKey"] = "clave_jwt_secreta_de_prueba_32_caracteres_minimo_para_test_ok!"
        };

        return new Microsoft.Extensions.Configuration.ConfigurationBuilder()
            .AddInMemoryCollection(configData!)
            .Build();
    }

    private Microsoft.Extensions.Configuration.IConfiguration CrearConfiguracionConExpiracionCorta()
    {
        var configData = new Dictionary<string, string>
        {
            ["Jwt:Issuer"] = "https://test.com",
            ["Jwt:Audience"] = "https://test.com",
            ["Jwt:AccessTokenExpirationMinutes"] = "-1",
            ["KeyVault:JwtSecretKey"] = "clave_jwt_secreta_de_prueba_32_caracteres_minimo_para_test_ok!"
        };

        return new Microsoft.Extensions.Configuration.ConfigurationBuilder()
            .AddInMemoryCollection(configData!)
            .Build();
    }
}

