using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;

namespace SaludSa.Compartido.PruebasUnitarias.Infraestructura.Conexiones.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioEncriptacion"/>.
/// </summary>
public class ServicioEncriptacionPruebasUnitarias
{
    private const string ClaveValida = "clave-encriptacion-prueba-32";

    [Fact]
    public void Constructor_ClaveNula_DeberiaLanzarArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() => new ServicioEncriptacion(null!));
        Assert.Equal("claveEncriptacion", ex.ParamName);
        Assert.Contains("clave de encriptación es requerida", ex.Message);
    }

    [Fact]
    public void Constructor_ClaveVacia_DeberiaLanzarArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() => new ServicioEncriptacion(string.Empty));
        Assert.Equal("claveEncriptacion", ex.ParamName);
    }

    [Fact]
    public void Encriptar_TextoPlanoNulo_DeberiaLanzarArgumentException()
    {
        var servicio = new ServicioEncriptacion(ClaveValida);
        var ex = Assert.Throws<ArgumentException>(() => servicio.Encriptar(null!));
        Assert.Equal("textoPlano", ex.ParamName);
    }

    [Fact]
    public void Encriptar_TextoPlanoVacio_DeberiaLanzarArgumentException()
    {
        var servicio = new ServicioEncriptacion(ClaveValida);
        var ex = Assert.Throws<ArgumentException>(() => servicio.Encriptar(string.Empty));
        Assert.Equal("textoPlano", ex.ParamName);
    }

    [Fact]
    public void Encriptar_TextoValido_DeberiaRetornarBase64NoVacio()
    {
        var servicio = new ServicioEncriptacion(ClaveValida);
        var encriptado = servicio.Encriptar("texto secreto");
        Assert.False(string.IsNullOrEmpty(encriptado));
        var buffer = new byte[encriptado.Length];
        Assert.True(Convert.TryFromBase64String(encriptado, buffer, out _));
    }

    [Fact]
    public void EncriptarYDesencriptar_TextoValido_DeberiaRecuperarTextoOriginal()
    {
        var servicio = new ServicioEncriptacion(ClaveValida);
        const string original = "datos sensibles 123";
        var encriptado = servicio.Encriptar(original);
        var desencriptado = servicio.Desencriptar(encriptado);
        Assert.Equal(original, desencriptado);
    }

    [Fact]
    public void Desencriptar_TextoEncriptadoNulo_DeberiaLanzarArgumentException()
    {
        var servicio = new ServicioEncriptacion(ClaveValida);
        var ex = Assert.Throws<ArgumentException>(() => servicio.Desencriptar(null!));
        Assert.Equal("textoEncriptado", ex.ParamName);
    }

    [Fact]
    public void Desencriptar_TextoEncriptadoVacio_DeberiaLanzarArgumentException()
    {
        var servicio = new ServicioEncriptacion(ClaveValida);
        var ex = Assert.Throws<ArgumentException>(() => servicio.Desencriptar(string.Empty));
        Assert.Equal("textoEncriptado", ex.ParamName);
    }

    [Fact]
    public void Desencriptar_TextoNoValidoBase64_DeberiaLanzarInvalidOperationException()
    {
        var servicio = new ServicioEncriptacion(ClaveValida);
        var ex = Assert.Throws<InvalidOperationException>(() => servicio.Desencriptar("no-es-base64!!!"));
        Assert.Contains("desencriptar", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void GenerarTokenSeguro_LongitudMenorA16_DeberiaLanzarArgumentException()
    {
        var servicio = new ServicioEncriptacion(ClaveValida);
        var ex = Assert.Throws<ArgumentException>(() => servicio.GenerarTokenSeguro(15));
        Assert.Equal("longitudBytes", ex.ParamName);
        Assert.Contains("mínima es 16", ex.Message);
    }

    [Fact]
    public void GenerarTokenSeguro_LongitudValida_DeberiaRetornarBase64NoVacio()
    {
        var servicio = new ServicioEncriptacion(ClaveValida);
        var token = servicio.GenerarTokenSeguro(32);
        Assert.False(string.IsNullOrEmpty(token));
        var buffer = new byte[token.Length];
        Assert.True(Convert.TryFromBase64String(token, buffer, out _));
    }

    [Fact]
    public void GenerarTokenSeguro_DosLlamadas_DeberianProducirValoresDiferentes()
    {
        var servicio = new ServicioEncriptacion(ClaveValida);
        var token1 = servicio.GenerarTokenSeguro(32);
        var token2 = servicio.GenerarTokenSeguro(32);
        Assert.NotEqual(token1, token2);
    }
}
