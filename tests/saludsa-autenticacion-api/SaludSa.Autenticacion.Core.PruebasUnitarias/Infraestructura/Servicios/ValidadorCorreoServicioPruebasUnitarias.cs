using SaludSa.Autenticacion.Infraestructura.Servicios;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Infraestructura.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ValidadorCorreoServicio"/>.
/// </summary>
public class ValidadorCorreoServicioPruebasUnitarias
{
    private readonly ValidadorCorreoServicio _servicio = new();

    /// <summary>
    /// Correos con formato RFC típico deben aceptarse.
    /// </summary>
    [Theory]
    [InlineData("a@b.co")]
    [InlineData("usuario.nombre+tag@dominio.com")]
    [InlineData("User@Sub.DOMINIO.org")]
    public void ValidarFormato_CorreosValidos_DebeRetornarTrue(string correo)
    {
        Assert.True(_servicio.ValidarFormato(correo));
    }

    /// <summary>
    /// Entradas vacías o solo espacios deben rechazarse.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidarFormato_VacioOBlancos_DebeRetornarFalse(string correo)
    {
        Assert.False(_servicio.ValidarFormato(correo));
    }

    /// <summary>
    /// Referencia nula debe tratarse como inválido.
    /// </summary>
    [Fact]
    public void ValidarFormato_Nulo_DebeRetornarFalse()
    {
        Assert.False(_servicio.ValidarFormato(null!));
    }

    /// <summary>
    /// Formatos incorrectos deben rechazarse.
    /// </summary>
    [Theory]
    [InlineData("sin-arroba.com")]
    [InlineData("@nodominio")]
    [InlineData("espacio @x.com")]
    public void ValidarFormato_CorreosInvalidos_DebeRetornarFalse(string correo)
    {
        Assert.False(_servicio.ValidarFormato(correo));
    }

    /// <summary>
    /// Longitud mayor a 254 caracteres (RFC 5321) debe rechazarse sin evaluar regex.
    /// </summary>
    [Fact]
    public void ValidarFormato_LongitudMayor254_DebeRetornarFalse()
    {
        var local = new string('a', 250);
        var correo = $"{local}@x.co";

        Assert.False(_servicio.ValidarFormato(correo));
    }
}
