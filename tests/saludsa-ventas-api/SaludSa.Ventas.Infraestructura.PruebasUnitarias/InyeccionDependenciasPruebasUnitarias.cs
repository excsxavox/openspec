using System.Reflection;
using SaludSa.Ventas.Infraestructura;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias;

/// <summary>
/// Pruebas unitarias para <see cref="InyeccionDependencias"/> (método NormalizarBaseUri vía reflexión).
/// </summary>
public class InyeccionDependenciasPruebasUnitarias
{
    /// <summary>
    /// NormalizarBaseUri es private static; se invoca por reflexión para cubrir líneas y condiciones.
    /// </summary>
    private static Uri InvocarNormalizarBaseUri(string baseUrl)
    {
        var tipo = typeof(InyeccionDependencias);
        var metodo = tipo.GetMethod("NormalizarBaseUri", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("No se encontró el método NormalizarBaseUri.");
        return (Uri)metodo.Invoke(null, new object[] { baseUrl })!;
    }

    [Fact]
    public void NormalizarBaseUri_ConBaseUrlNula_DeberiaLanzarArgumentException()
    {
        var ex = Assert.Throws<TargetInvocationException>(() => InvocarNormalizarBaseUri(null!));
        Assert.IsType<ArgumentException>(ex.InnerException);
        Assert.Equal("baseUrl", ((ArgumentException)ex.InnerException!).ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void NormalizarBaseUri_ConBaseUrlVaciaOBlanco_DeberiaLanzarArgumentException(string baseUrl)
    {
        var ex = Assert.Throws<TargetInvocationException>(() => InvocarNormalizarBaseUri(baseUrl));
        Assert.IsType<ArgumentException>(ex.InnerException);
    }

    [Fact]
    public void NormalizarBaseUri_ConUrlSinBarraFinal_DeberiaAgregarBarra()
    {
        var resultado = InvocarNormalizarBaseUri("https://example.com");

        Assert.NotNull(resultado);
        Assert.EndsWith("/", resultado.AbsoluteUri);
        Assert.Equal("https://example.com/", resultado.AbsoluteUri);
    }

    [Fact]
    public void NormalizarBaseUri_ConUrlConBarraFinal_DeberiaMantenerUnaSolaBarra()
    {
        var resultado = InvocarNormalizarBaseUri("https://api.test.com/");

        Assert.NotNull(resultado);
        Assert.Equal("https://api.test.com/", resultado.AbsoluteUri);
    }

    [Fact]
    public void NormalizarBaseUri_ConUrlConEspaciosAlFinal_DeberiaRecortarYAgregarBarra()
    {
        var resultado = InvocarNormalizarBaseUri("  https://endpoint.com  ");

        Assert.NotNull(resultado);
        Assert.EndsWith("/", resultado.AbsoluteUri);
    }
}
