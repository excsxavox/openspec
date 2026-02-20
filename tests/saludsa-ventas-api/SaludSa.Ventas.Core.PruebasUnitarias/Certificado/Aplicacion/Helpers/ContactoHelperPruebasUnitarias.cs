using System.Reflection;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="ContactoHelper"/>.
/// </summary>
public class ContactoHelperPruebasUnitarias
{
    private static Contacto CrearContactoConNombres(string nombres, string apellidos)
    {
        var configuracion = new Contacto.ContactoConfiguracion
        {
            IdCatTipoContacto = "REPRESENTANTE_LEGAL",
            Identificacion = "1234567890",
            Nombres = nombres,
            Apellidos = apellidos,
            Correo = "test@test.com",
            Telefonos = "1234567890",
            IdAffinity = null
        };
        
        return new Contacto(Guid.NewGuid(), configuracion, "test-user");
    }

    /// <summary>
    /// Crea un contacto con valores específicos usando reflection para casos de prueba edge
    /// donde la entidad requiere valores válidos pero queremos probar el comportamiento del helper
    /// </summary>
    private static Contacto CrearContactoConValoresEspecificos(string nombres, string apellidos)
    {
        // Crear contacto con valores válidos primero
        var contacto = CrearContactoConNombres("ValorTemporal", "ValorTemporal");
        
        // Usar reflection para establecer los valores específicos que queremos probar
        // Las propiedades tienen setters privados, así que necesitamos usar NonPublic
        var nombresProperty = typeof(Contacto).GetProperty("Nombres", BindingFlags.Public | BindingFlags.Instance);
        var apellidosProperty = typeof(Contacto).GetProperty("Apellidos", BindingFlags.Public | BindingFlags.Instance);
        
        if (nombresProperty != null)
        {
            var setter = nombresProperty.GetSetMethod(nonPublic: true);
            setter?.Invoke(contacto, new object[] { nombres });
        }
        
        if (apellidosProperty != null)
        {
            var setter = apellidosProperty.GetSetMethod(nonPublic: true);
            setter?.Invoke(contacto, new object[] { apellidos });
        }
        
        return contacto;
    }

    [Fact]
    public void ConstruirNombreCompletoDesdeContacto_ConNombresYApellidos_DeberiaRetornarNombreCompleto()
    {
        var contacto = CrearContactoConNombres("Juan", "Pérez");

        var resultado = ContactoHelper.ConstruirNombreCompletoDesdeContacto(contacto);

        Assert.Equal("Juan Pérez", resultado);
    }

    [Fact]
    public void ConstruirNombreCompletoDesdeContacto_SoloConNombres_DeberiaRetornarSoloNombres()
    {
        // La entidad Contacto requiere apellidos, así que usamos reflection para establecer solo nombres
        var contacto = CrearContactoConValoresEspecificos("Juan", "");

        var resultado = ContactoHelper.ConstruirNombreCompletoDesdeContacto(contacto);

        Assert.Equal("Juan", resultado);
    }

    [Fact]
    public void ConstruirNombreCompletoDesdeContacto_SoloConApellidos_DeberiaRetornarSoloApellidos()
    {
        // La entidad Contacto requiere nombres, así que usamos reflection para establecer solo apellidos
        var contacto = CrearContactoConValoresEspecificos("", "Pérez");

        var resultado = ContactoHelper.ConstruirNombreCompletoDesdeContacto(contacto);

        Assert.Equal("Pérez", resultado);
    }

    [Fact]
    public void ConstruirNombreCompletoDesdeContacto_SinNombresNiApellidos_DeberiaRetornarNull()
    {
        // La entidad Contacto requiere nombres y apellidos, así que usamos reflection para simular valores vacíos
        var contacto = CrearContactoConValoresEspecificos("", "");

        var resultado = ContactoHelper.ConstruirNombreCompletoDesdeContacto(contacto);

        Assert.Null(resultado);
    }

    [Fact]
    public void ConstruirNombreCompletoDesdeContacto_ConContactoNull_DeberiaRetornarNull()
    {
        Contacto? contacto = null;

        var resultado = ContactoHelper.ConstruirNombreCompletoDesdeContacto(contacto);

        Assert.Null(resultado);
    }

    [Fact]
    public void ConstruirNombreCompletoDesdeContacto_ConEspaciosEnBlanco_DeberiaRetornarNombreCompleto()
    {
        // El constructor de Contacto hace Trim() de los valores, así que los espacios se eliminan
        // El helper luego une los valores ya limpios con un solo espacio
        var contacto = CrearContactoConNombres("  Juan  ", "  Pérez  ");

        var resultado = ContactoHelper.ConstruirNombreCompletoDesdeContacto(contacto);

        // Después del Trim() en el constructor, los valores son "Juan" y "Pérez"
        // El helper los une con un espacio: "Juan Pérez"
        Assert.Equal("Juan Pérez", resultado);
    }

    [Fact]
    public void ConstruirNombreCompletoDesdeContacto_ConNombresVacios_DeberiaRetornarNull()
    {
        // La entidad Contacto requiere nombres y apellidos no vacíos, así que usamos reflection para simular valores vacíos
        var contacto = CrearContactoConValoresEspecificos("   ", "   ");

        var resultado = ContactoHelper.ConstruirNombreCompletoDesdeContacto(contacto);

        Assert.Null(resultado);
    }
}
