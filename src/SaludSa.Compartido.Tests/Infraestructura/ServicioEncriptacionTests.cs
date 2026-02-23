using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;
using Xunit;

namespace SaludSa.Compartido.Tests.Infraestructura;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioEncriptacion"/>.
/// </summary>
public class ServicioEncriptacionTests
{
    private const string ClavePrueba = "ClaveSecretaParaTests123";

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Constructor_ClaveNulaOVacia_LanzaArgumentException(string? clave)
    {
        var ex = Assert.Throws<ArgumentException>(() => new ServicioEncriptacion(clave!));
        Assert.Equal("claveEncriptacion", ex.ParamName);
    }

    [Fact]
    public void Encriptar_TextoNuloOVacio_LanzaArgumentException()
    {
        var servicio = new ServicioEncriptacion(ClavePrueba);
        Assert.Throws<ArgumentException>(() => servicio.Encriptar(""));
        Assert.Throws<ArgumentException>(() => servicio.Encriptar(null!));
    }

    [Fact]
    public void Desencriptar_TextoNuloOVacio_LanzaArgumentException()
    {
        var servicio = new ServicioEncriptacion(ClavePrueba);
        Assert.Throws<ArgumentException>(() => servicio.Desencriptar(""));
        Assert.Throws<ArgumentException>(() => servicio.Desencriptar(null!));
    }

    [Fact]
    public void EncriptarYDesencriptar_TextoPlano_RecuperaTextoOriginal()
    {
        var servicio = new ServicioEncriptacion(ClavePrueba);
        var texto = "Texto secreto 123";
        var encriptado = servicio.Encriptar(texto);
        Assert.NotNull(encriptado);
        Assert.NotEqual(texto, encriptado);
        var desencriptado = servicio.Desencriptar(encriptado);
        Assert.Equal(texto, desencriptado);
    }

    [Fact]
    public void Encriptar_TextoDiferente_ProduceBase64Distinto()
    {
        var servicio = new ServicioEncriptacion(ClavePrueba);
        var e1 = servicio.Encriptar("A");
        var e2 = servicio.Encriptar("B");
        Assert.NotEqual(e1, e2);
    }

    [Fact]
    public void GenerarTokenSeguro_LongitudMinima_LanzaArgumentException()
    {
        var servicio = new ServicioEncriptacion(ClavePrueba);
        var ex = Assert.Throws<ArgumentException>(() => servicio.GenerarTokenSeguro(15));
        Assert.Equal("longitudBytes", ex.ParamName);
    }

    [Fact]
    public void GenerarTokenSeguro_GeneraBase64Valido()
    {
        var servicio = new ServicioEncriptacion(ClavePrueba);
        var token = servicio.GenerarTokenSeguro(32);
        Assert.NotNull(token);
        var bytes = Convert.FromBase64String(token);
        Assert.Equal(32, bytes.Length);
    }

    [Fact]
    public void Desencriptar_TextoNoBase64OInvalido_LanzaInvalidOperationException()
    {
        var servicio = new ServicioEncriptacion(ClavePrueba);
        Assert.Throws<InvalidOperationException>(() => servicio.Desencriptar("no-es-base64!!!"));
    }
}
