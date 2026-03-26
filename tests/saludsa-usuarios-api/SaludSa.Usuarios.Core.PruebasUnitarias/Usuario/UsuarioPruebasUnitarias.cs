namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario;

public class UsuarioPruebasUnitarias
{
    [Fact]
    public void Usuario_Tipo_DeberiaExistir()
    {
        // Arrange & Act
        var tipo = typeof(SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario);

        // Assert
        Assert.NotNull(tipo);
    }

    [Fact]
    public void Usuario_PropiedadesBasicas_DeberianExistir()
    {
        // Arrange
        var tipo = typeof(SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario);

        // Assert
        Assert.NotNull(tipo.GetProperty("IdUsuario"));
        Assert.NotNull(tipo.GetProperty("Nombre"));
        Assert.NotNull(tipo.GetProperty("Correo"));
        Assert.NotNull(tipo.GetProperty("NombreCompleto"));
    }
}
