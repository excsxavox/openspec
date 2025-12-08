using Usuarios.Dominio.Entidades;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario;

public class UsuarioPruebasUnitarias
{
    [Fact]
    public void Usuario_Crear_DeberiaCrearInstanciaValida()
    {
        // Arrange & Act
        var usuario = new Usuarios.Dominio.Entidades.Usuario();

        // Assert
        Assert.NotNull(usuario);
    }

    [Fact]
    public void Usuario_PropiedadesBasicas_DeberianExistir()
    {
        // Arrange
        var usuario = new Usuarios.Dominio.Entidades.Usuario
        {
            Id = Guid.NewGuid(),
            Nombre = "Usuario de Prueba",
            Email = "test@ejemplo.com"
        };

        // Assert
        Assert.NotEqual(Guid.Empty, usuario.Id);
        Assert.Equal("Usuario de Prueba", usuario.Nombre);
        Assert.Equal("test@ejemplo.com", usuario.Email);
    }
}
