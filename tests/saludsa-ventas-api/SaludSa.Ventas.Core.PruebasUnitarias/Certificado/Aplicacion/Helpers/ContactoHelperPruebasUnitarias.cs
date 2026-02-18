using Moq;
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
        var contacto = CrearContactoConNombres("Juan", "");

        var resultado = ContactoHelper.ConstruirNombreCompletoDesdeContacto(contacto);

        Assert.Equal("Juan", resultado);
    }

    [Fact]
    public void ConstruirNombreCompletoDesdeContacto_SoloConApellidos_DeberiaRetornarSoloApellidos()
    {
        var contacto = CrearContactoConNombres("", "Pérez");

        var resultado = ContactoHelper.ConstruirNombreCompletoDesdeContacto(contacto);

        Assert.Equal("Pérez", resultado);
    }

    [Fact]
    public void ConstruirNombreCompletoDesdeContacto_SinNombresNiApellidos_DeberiaRetornarNull()
    {
        var contacto = CrearContactoConNombres("", "");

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
        var contacto = CrearContactoConNombres("  Juan  ", "  Pérez  ");

        var resultado = ContactoHelper.ConstruirNombreCompletoDesdeContacto(contacto);

        Assert.Equal("  Juan      Pérez  ", resultado);
    }

    [Fact]
    public void ConstruirNombreCompletoDesdeContacto_ConNombresVacios_DeberiaRetornarNull()
    {
        var contacto = CrearContactoConNombres("   ", "   ");

        var resultado = ContactoHelper.ConstruirNombreCompletoDesdeContacto(contacto);

        Assert.Null(resultado);
    }
}
