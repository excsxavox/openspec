using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="InfoClienteContactoMapeoHelper"/>.
/// </summary>
public class InfoClienteContactoMapeoHelperPruebasUnitarias
{
    #region MapearDatosContacto

    [Fact]
    public void MapearDatosContacto_ConContactoSinRol_DeberiaAsignarTipoTitular()
    {
        var idContacto = Guid.NewGuid();
        var info = new InfoClienteDominio
        {
            Contactos = new List<ContactoInfoDominio>
            {
                new()
                {
                    IdContacto = idContacto,
                    Telefono = "0986752950",
                    Telefono2 = null,
                    Telefono3 = null
                }
            }
        };

        var resultado = InfoClienteContactoMapeoHelper.MapearDatosContacto(info, null, null);

        Assert.Single(resultado.Contactos);
        Assert.Equal("titular", resultado.Contactos[0].TipoContacto);
        Assert.Equal("09", resultado.Contactos[0].TipoTelefono);
        Assert.Equal("098 675 2950", resultado.Contactos[0].Numero);
        Assert.Equal(idContacto.ToString(), resultado.Contactos[0].Id);
    }

    [Fact]
    public void MapearDatosContacto_ConRolContratante_DeberiaAsignarTipoContratante()
    {
        var info = new InfoClienteDominio
        {
            Contactos = new List<ContactoInfoDominio>
            {
                new() { IdContacto = Guid.NewGuid(), Telefono = "022345678", Telefono2 = null, Telefono3 = null }
            }
        };

        var resultado = InfoClienteContactoMapeoHelper.MapearDatosContacto(info, null, "Contratante");

        Assert.Single(resultado.Contactos);
        Assert.Equal("contratante", resultado.Contactos[0].TipoContacto);
    }

    [Fact]
    public void MapearDatosContacto_ConTelefono2YTelefono3_DeberiaIncluirTresContactos()
    {
        var idContacto = Guid.NewGuid();
        var info = new InfoClienteDominio
        {
            Contactos = new List<ContactoInfoDominio>
            {
                new()
                {
                    IdContacto = idContacto,
                    Telefono = "0981111111",
                    Telefono2 = "0982222222",
                    Telefono3 = "0983333333"
                }
            }
        };

        var resultado = InfoClienteContactoMapeoHelper.MapearDatosContacto(info);

        Assert.Equal(3, resultado.Contactos.Count);
        Assert.Equal(idContacto.ToString(), resultado.Contactos[0].Id);
        Assert.Equal($"{idContacto}-2", resultado.Contactos[1].Id);
        Assert.Equal($"{idContacto}-3", resultado.Contactos[2].Id);
    }

    [Fact]
    public void MapearDatosContacto_SinContactos_DeberiaRetornarListaVacia()
    {
        var info = new InfoClienteDominio { Contactos = new List<ContactoInfoDominio>() };

        var resultado = InfoClienteContactoMapeoHelper.MapearDatosContacto(info);

        Assert.Empty(resultado.Contactos);
    }

    [Fact]
    public void MapearDatosContacto_ConTelefonoVacio_NoDeberiaAgregarContactoParaEseCampo()
    {
        var info = new InfoClienteDominio
        {
            Contactos = new List<ContactoInfoDominio>
            {
                new() { IdContacto = Guid.NewGuid(), Telefono = "", Telefono2 = "0982222222", Telefono3 = null }
            }
        };

        var resultado = InfoClienteContactoMapeoHelper.MapearDatosContacto(info);

        Assert.Single(resultado.Contactos);
        Assert.Equal("098 222 2222", resultado.Contactos[0].Numero);
    }

    #endregion

    #region MapearContactosConTipo

    [Fact]
    public void MapearContactosConTipo_ConTipoContratante_DeberiaAsignarTipoEnTodos()
    {
        var idContacto = Guid.NewGuid();
        var contactos = new List<ContactoInfoDominio>
        {
            new() { IdContacto = idContacto, Telefono = "0987654321", Telefono2 = null, Telefono3 = null }
        };

        var resultado = InfoClienteContactoMapeoHelper.MapearContactosConTipo(contactos, "contratante");

        Assert.Single(resultado);
        Assert.Equal("contratante", resultado[0].TipoContacto);
        Assert.Equal("098 765 4321", resultado[0].Numero);
    }

    [Fact]
    public void MapearContactosConTipo_ListaVacia_DeberiaRetornarListaVacia()
    {
        var resultado = InfoClienteContactoMapeoHelper.MapearContactosConTipo(new List<ContactoInfoDominio>(), "titular");

        Assert.Empty(resultado);
    }

    #endregion

    #region ResolverTipoContactoDesdeRol

    [Fact]
    public void ResolverTipoContactoDesdeRol_Null_DeberiaRetornarTitular()
    {
        var resultado = InfoClienteContactoMapeoHelper.ResolverTipoContactoDesdeRol(null);
        Assert.Equal("titular", resultado);
    }

    [Fact]
    public void ResolverTipoContactoDesdeRol_Vacio_DeberiaRetornarTitular()
    {
        var resultado = InfoClienteContactoMapeoHelper.ResolverTipoContactoDesdeRol("   ");
        Assert.Equal("titular", resultado);
    }

    [Fact]
    public void ResolverTipoContactoDesdeRol_Contratante_DeberiaRetornarContratante()
    {
        var resultado = InfoClienteContactoMapeoHelper.ResolverTipoContactoDesdeRol("Contratante");
        Assert.Equal("contratante", resultado);
    }

    [Fact]
    public void ResolverTipoContactoDesdeRol_ContratanteMinusculas_DeberiaRetornarContratante()
    {
        var resultado = InfoClienteContactoMapeoHelper.ResolverTipoContactoDesdeRol("contratante");
        Assert.Equal("contratante", resultado);
    }

    [Fact]
    public void ResolverTipoContactoDesdeRol_Titular_DeberiaRetornarTitular()
    {
        var resultado = InfoClienteContactoMapeoHelper.ResolverTipoContactoDesdeRol("Titular");
        Assert.Equal("titular", resultado);
    }

    #endregion

    #region MapearTipoContacto

    [Fact]
    public void MapearTipoContacto_NullOVacio_DeberiaRetornarTitular()
    {
        Assert.Equal("titular", InfoClienteContactoMapeoHelper.MapearTipoContacto(null!));
        Assert.Equal("titular", InfoClienteContactoMapeoHelper.MapearTipoContacto(""));
        Assert.Equal("titular", InfoClienteContactoMapeoHelper.MapearTipoContacto("   "));
    }

    [Fact]
    public void MapearTipoContacto_ContieneTitular_DeberiaRetornarTitular()
    {
        Assert.Equal("titular", InfoClienteContactoMapeoHelper.MapearTipoContacto("TITULAR"));
        Assert.Equal("titular", InfoClienteContactoMapeoHelper.MapearTipoContacto("id_titular"));
    }

    [Fact]
    public void MapearTipoContacto_ContieneConyuge_DeberiaRetornarConyuge()
    {
        Assert.Equal("conyuge", InfoClienteContactoMapeoHelper.MapearTipoContacto("CONYUGE"));
        Assert.Equal("conyuge", InfoClienteContactoMapeoHelper.MapearTipoContacto("CÓNYUGE"));
        Assert.Equal("conyuge", InfoClienteContactoMapeoHelper.MapearTipoContacto("CONYUGUE"));
    }

    [Fact]
    public void MapearTipoContacto_OtroCodigo_DeberiaRetornarOtro()
    {
        Assert.Equal("otro", InfoClienteContactoMapeoHelper.MapearTipoContacto("REPR_LEGAL"));
    }

    #endregion

    #region DeterminarTipoTelefono

    [Fact]
    public void DeterminarTipoTelefono_NullOVacio_DeberiaRetornar09()
    {
        Assert.Equal("09", InfoClienteContactoMapeoHelper.DeterminarTipoTelefono(null!));
        Assert.Equal("09", InfoClienteContactoMapeoHelper.DeterminarTipoTelefono(""));
    }

    [Fact]
    public void DeterminarTipoTelefono_Celular10Digitos_DeberiaRetornar09()
    {
        Assert.Equal("09", InfoClienteContactoMapeoHelper.DeterminarTipoTelefono("0986752950"));
        Assert.Equal("09", InfoClienteContactoMapeoHelper.DeterminarTipoTelefono("5930986752950"));
    }

    [Fact]
    public void DeterminarTipoTelefono_Celular9Digitos_DeberiaRetornar09()
    {
        Assert.Equal("09", InfoClienteContactoMapeoHelper.DeterminarTipoTelefono("986752950"));
    }

    [Fact]
    public void DeterminarTipoTelefono_Pichincha_DeberiaRetornar02Pichincha()
    {
        Assert.Equal("02-pichincha", InfoClienteContactoMapeoHelper.DeterminarTipoTelefono("022345678"));
    }

    [Fact]
    public void DeterminarTipoTelefono_Azuay_DeberiaRetornar03Azuay()
    {
        Assert.Equal("03-azuay", InfoClienteContactoMapeoHelper.DeterminarTipoTelefono("032345678"));
    }

    [Fact]
    public void DeterminarTipoTelefono_Guayas_DeberiaRetornar04Guayas()
    {
        Assert.Equal("04-guayas", InfoClienteContactoMapeoHelper.DeterminarTipoTelefono("042345678"));
    }

    [Fact]
    public void DeterminarTipoTelefono_OtroPrefijo_DeberiaRetornar05Otros()
    {
        Assert.Equal("05-otros", InfoClienteContactoMapeoHelper.DeterminarTipoTelefono("052345678"));
    }

    [Fact]
    public void DeterminarTipoTelefono_ConEspaciosYGuiones_DeberiaNormalizar()
    {
        Assert.Equal("09", InfoClienteContactoMapeoHelper.DeterminarTipoTelefono("098 675 2950"));
        Assert.Equal("02-pichincha", InfoClienteContactoMapeoHelper.DeterminarTipoTelefono("02-2345678"));
    }

    #endregion

    #region FormatearTelefono

    [Fact]
    public void FormatearTelefono_NullOVacio_DeberiaRetornarVacio()
    {
        Assert.Equal(string.Empty, InfoClienteContactoMapeoHelper.FormatearTelefono(null!, "09"));
        Assert.Equal(string.Empty, InfoClienteContactoMapeoHelper.FormatearTelefono("", "09"));
        Assert.Equal(string.Empty, InfoClienteContactoMapeoHelper.FormatearTelefono("   ", "09"));
    }

    [Fact]
    public void FormatearTelefono_Celular10Digitos_DeberiaFormatearConEspacios()
    {
        var resultado = InfoClienteContactoMapeoHelper.FormatearTelefono("0986752950", "09");
        Assert.Equal("098 675 2950", resultado);
    }

    [Fact]
    public void FormatearTelefono_Celular9Digitos_DeberiaFormatearConEspacios()
    {
        var resultado = InfoClienteContactoMapeoHelper.FormatearTelefono("986752950", "09");
        Assert.Equal("986 752 950", resultado);
    }

    [Fact]
    public void FormatearTelefono_CelularCon593_DeberiaQuitarPrefijoYFormatear()
    {
        var resultado = InfoClienteContactoMapeoHelper.FormatearTelefono("+593 098 675 2950", "09");
        Assert.Equal("098 675 2950", resultado);
    }

    [Fact]
    public void FormatearTelefono_FijoPichincha_DeberiaFormatearConGuion()
    {
        var resultado = InfoClienteContactoMapeoHelper.FormatearTelefono("022771234", "02-pichincha");
        Assert.Equal("02-277 1234", resultado);
    }

    [Fact]
    public void FormatearTelefono_FijoAzuay_DeberiaFormatearConGuion()
    {
        var resultado = InfoClienteContactoMapeoHelper.FormatearTelefono("032345678", "03-azuay");
        Assert.Equal("03-234 5678", resultado);
    }

    [Fact]
    public void FormatearTelefono_FijoGuayas_DeberiaFormatearConGuion()
    {
        var resultado = InfoClienteContactoMapeoHelper.FormatearTelefono("042345678", "04-guayas");
        Assert.Equal("04-234 5678", resultado);
    }

    [Fact]
    public void FormatearTelefono_Tipo05Otros_DeberiaRetornarTelefonoTrim()
    {
        var resultado = InfoClienteContactoMapeoHelper.FormatearTelefono("052345678", "05-otros");
        Assert.Equal("052345678", resultado);
    }

    [Fact]
    public void FormatearTelefono_Solo593_DeberiaRetornarTrimOriginal()
    {
        var resultado = InfoClienteContactoMapeoHelper.FormatearTelefono("593", "09");
        Assert.Equal("593", resultado);
    }

    #endregion
}
