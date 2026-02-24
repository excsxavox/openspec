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
