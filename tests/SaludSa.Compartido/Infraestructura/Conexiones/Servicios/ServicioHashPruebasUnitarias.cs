using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;

namespace SaludSa.Compartido.PruebasUnitarias.Infraestructura.Conexiones.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioHash"/>.
/// </summary>
public class ServicioHashPruebasUnitarias
{
    private readonly ServicioHash _servicio = new();

    [Fact]
    public void GenerarSha256_TextoNulo_DeberiaLanzarArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() => _servicio.GenerarSha256(null!));
        Assert.Equal("texto", ex.ParamName);
        Assert.Contains("no puede ser nulo o vacío", ex.Message);
    }

    [Fact]
    public void GenerarSha256_TextoVacio_DeberiaLanzarArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() => _servicio.GenerarSha256(string.Empty));
        Assert.Equal("texto", ex.ParamName);
    }

    [Fact]
    public void GenerarSha256_TextoValido_DeberiaRetornarHashHex64Caracteres()
    {
        const string texto = "prueba";
        var hash = _servicio.GenerarSha256(texto);
        Assert.Equal(64, hash.Length);
        Assert.True(hash.All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f')));
        Assert.Equal(hash, hash.ToLowerInvariant());
    }

    [Fact]
    public void GenerarSha256_TextoValido_DeberiaSerDeterminista()
    {
        const string texto = "mismo";
        var hash1 = _servicio.GenerarSha256(texto);
        var hash2 = _servicio.GenerarSha256(texto);
        Assert.Equal(hash1, hash2);
    }

    [Fact]
    public void GenerarSha512_TextoNulo_DeberiaLanzarArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() => _servicio.GenerarSha512(null!));
        Assert.Equal("texto", ex.ParamName);
    }

    [Fact]
    public void GenerarSha512_TextoVacio_DeberiaLanzarArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() => _servicio.GenerarSha512(string.Empty));
        Assert.Equal("texto", ex.ParamName);
    }

    [Fact]
    public void GenerarSha512_TextoValido_DeberiaRetornarHashHex128Caracteres()
    {
        const string texto = "prueba";
        var hash = _servicio.GenerarSha512(texto);
        Assert.Equal(128, hash.Length);
        Assert.True(hash.All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f')));
    }

    [Fact]
    public void VerificarSha256_TextoNulo_DeberiaRetornarFalse()
    {
        Assert.False(_servicio.VerificarSha256(null!, "abc"));
    }

    [Fact]
    public void VerificarSha256_HashNulo_DeberiaRetornarFalse()
    {
        Assert.False(_servicio.VerificarSha256("texto", null!));
    }

    [Fact]
    public void VerificarSha256_TextoVacio_DeberiaRetornarFalse()
    {
        Assert.False(_servicio.VerificarSha256(string.Empty, "abc"));
    }

    [Fact]
    public void VerificarSha256_TextoCoincideConHash_DeberiaRetornarTrue()
    {
        const string texto = "verificar";
        var hash = _servicio.GenerarSha256(texto);
        Assert.True(_servicio.VerificarSha256(texto, hash));
    }

    [Fact]
    public void VerificarSha256_TextoNoCoincide_DeberiaRetornarFalse()
    {
        const string texto = "verificar";
        var hash = _servicio.GenerarSha256(texto);
        Assert.False(_servicio.VerificarSha256("otro", hash));
    }

    [Fact]
    public void VerificarSha256_HashEnMayusculas_DeberiaConsiderarIgualPorOrdinalIgnoreCase()
    {
        const string texto = "verificar";
        var hash = _servicio.GenerarSha256(texto);
        Assert.True(_servicio.VerificarSha256(texto, hash.ToUpperInvariant()));
    }

    [Fact]
    public void VerificarSha512_TextoNulo_DeberiaRetornarFalse()
    {
        Assert.False(_servicio.VerificarSha512(null!, "abc"));
    }

    [Fact]
    public void VerificarSha512_HashNulo_DeberiaRetornarFalse()
    {
        Assert.False(_servicio.VerificarSha512("texto", null!));
    }

    [Fact]
    public void VerificarSha512_TextoCoincideConHash_DeberiaRetornarTrue()
    {
        const string texto = "verificar512";
        var hash = _servicio.GenerarSha512(texto);
        Assert.True(_servicio.VerificarSha512(texto, hash));
    }

    [Fact]
    public void VerificarSha512_TextoNoCoincide_DeberiaRetornarFalse()
    {
        const string texto = "verificar512";
        var hash = _servicio.GenerarSha512(texto);
        Assert.False(_servicio.VerificarSha512("otro", hash));
    }
}
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;

namespace SaludSa.Compartido.PruebasUnitarias.Infraestructura.Conexiones.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioHash"/>.
/// </summary>
public class ServicioHashPruebasUnitarias
{
    private readonly ServicioHash _servicio = new();

    [Fact]
    public void GenerarSha256_ConTextoNull_DeberiaLanzarArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() => _servicio.GenerarSha256(null!));
        Assert.Equal("texto", ex.ParamName);
    }

    [Fact]
    public void GenerarSha256_ConTextoVacio_DeberiaLanzarArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() => _servicio.GenerarSha256(string.Empty));
        Assert.Equal("texto", ex.ParamName);
    }

    [Fact]
    public void GenerarSha256_ConTextoValido_DeberiaRetornarHashHexLowercase()
    {
        var hash = _servicio.GenerarSha256("test");
        Assert.NotNull(hash);
        Assert.True(hash.Length > 0);
        Assert.True(hash.All(c => char.IsAsciiHexDigit(c) && (c < 'A' || c > 'F')));
    }

    [Fact]
    public void GenerarSha256_ConMismoTexto_DeberiaRetornarMismoHash()
    {
        var hash1 = _servicio.GenerarSha256("repetible");
        var hash2 = _servicio.GenerarSha256("repetible");
        Assert.Equal(hash1, hash2);
    }

    [Fact]
    public void GenerarSha512_ConTextoNull_DeberiaLanzarArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() => _servicio.GenerarSha512(null!));
        Assert.Equal("texto", ex.ParamName);
    }

    [Fact]
    public void GenerarSha512_ConTextoVacio_DeberiaLanzarArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() => _servicio.GenerarSha512(string.Empty));
        Assert.Equal("texto", ex.ParamName);
    }

    [Fact]
    public void GenerarSha512_ConTextoValido_DeberiaRetornarHashHexLowercase()
    {
        var hash = _servicio.GenerarSha512("test");
        Assert.NotNull(hash);
        Assert.True(hash.Length > 0);
        Assert.True(hash.All(c => char.IsAsciiHexDigit(c) && (c < 'A' || c > 'F')));
    }

    [Fact]
    public void VerificarSha256_ConTextoNull_DeberiaRetornarFalse()
    {
        var resultado = _servicio.VerificarSha256(null!, "abc");
        Assert.False(resultado);
    }

    [Fact]
    public void VerificarSha256_ConHashNull_DeberiaRetornarFalse()
    {
        var resultado = _servicio.VerificarSha256("texto", null!);
        Assert.False(resultado);
    }

    [Fact]
    public void VerificarSha256_ConHashCorrecto_DeberiaRetornarTrue()
    {
        var texto = "verificar";
        var hash = _servicio.GenerarSha256(texto);
        Assert.True(_servicio.VerificarSha256(texto, hash));
    }

    [Fact]
    public void VerificarSha256_ConHashIncorrecto_DeberiaRetornarFalse()
    {
        Assert.False(_servicio.VerificarSha256("texto", "hashinvalido"));
    }

    [Fact]
    public void VerificarSha256_ConHashEnMayusculas_DeberiaRetornarTrue()
    {
        var texto = "case";
        var hash = _servicio.GenerarSha256(texto).ToUpperInvariant();
        Assert.True(_servicio.VerificarSha256(texto, hash));
    }

    [Fact]
    public void VerificarSha512_ConTextoNull_DeberiaRetornarFalse()
    {
        var resultado = _servicio.VerificarSha512(null!, "abc");
        Assert.False(resultado);
    }

    [Fact]
    public void VerificarSha512_ConHashCorrecto_DeberiaRetornarTrue()
    {
        var texto = "verificar512";
        var hash = _servicio.GenerarSha512(texto);
        Assert.True(_servicio.VerificarSha512(texto, hash));
    }

    [Fact]
    public void VerificarSha512_ConHashIncorrecto_DeberiaRetornarFalse()
    {
        Assert.False(_servicio.VerificarSha512("texto", "hashinvalido"));
    }
}
