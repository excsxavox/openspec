using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="InfoClienteMapeoHelper"/>.
/// </summary>
public class InfoClienteMapeoHelperPruebasUnitarias
{
    #region MapearDatosGeneralesDesdeMapas

    [Fact]
    public void MapearDatosGeneralesDesdeMapas_ConInfoCompleta_DeberiaMapearTodasLasPropiedades()
    {
        var info = new InfoClienteDominio
        {
            Nombres = "Juan",
            Apellidos = "Pérez",
            IdCatProvinciaResidencia = "P1",
            IdCatCiudadResidencia = "C1",
            IdCatGenero = "M",
            FechaNacimiento = new DateTime(1990, 5, 15),
            IdCatEstadoCivil = "SOLTERO",
            NumeroIdentificacion = "1234567890",
            IdCatNacionalidad = "EC",
            CorreoElectronico = "juan@test.com"
        };
        var catalogos = CrearCatalogosParaInfoVacios();

        var resultado = InfoClienteMapeoHelper.MapearDatosGeneralesDesdeMapas(info, catalogos);

        Assert.Equal("Juan", resultado.Nombres);
        Assert.Equal("Pérez", resultado.Apellidos);
        Assert.Equal("P1", resultado.IdProvincia);
        Assert.Equal("C1", resultado.IdCiudad);
        Assert.Equal("M", resultado.IdGenero);
        Assert.Equal("15/05/1990", resultado.FechaNacimiento);
        Assert.Equal("SOLTERO", resultado.IdEstadoCivil);
        Assert.Equal("1234567890", resultado.Identificacion);
        Assert.Equal("EC", resultado.IdPaisOrigen);
        Assert.Equal("0", resultado.NumeroHijos);
        Assert.Equal("juan@test.com", resultado.Correo);
        Assert.Equal(string.Empty, resultado.FechaFallecimiento);
        Assert.Null(resultado.Parroquia);
        Assert.Equal(string.Empty, resultado.RazonSocial);
    }

    [Fact]
    public void MapearDatosGeneralesDesdeMapas_ConRazonSocial_DeberiaMapearTrim()
    {
        var info = new InfoClienteDominio
        {
            RazonSocial = "  Empresa Demo S.A.  ",
        };
        var catalogos = CrearCatalogosParaInfoVacios();

        var resultado = InfoClienteMapeoHelper.MapearDatosGeneralesDesdeMapas(info, catalogos);

        Assert.Equal("Empresa Demo S.A.", resultado.RazonSocial);
    }

    [Fact]
    public void MapearDatosGeneralesDesdeMapas_ConParroquiaEnDomicilioYFechaFallecimiento_DeberiaMapearDesdeDominio()
    {
        var info = new InfoClienteDominio
        {
            DireccionDomicilio = new DireccionDominio { Parroquia = "  San José  " },
            FechaFallecimiento = new DateTime(2024, 3, 1)
        };
        var catalogos = CrearCatalogosParaInfoVacios();

        var resultado = InfoClienteMapeoHelper.MapearDatosGeneralesDesdeMapas(info, catalogos);

        Assert.Equal("San José", resultado.Parroquia);
        Assert.Equal("01/03/2024", resultado.FechaFallecimiento);
    }

    [Fact]
    public void MapearDatosGeneralesDesdeMapas_ConInfoNulls_DeberiaUsarStringEmpty()
    {
        var info = new InfoClienteDominio
        {
            Nombres = null,
            Apellidos = null
        };
        var catalogos = CrearCatalogosParaInfoVacios();

        var resultado = InfoClienteMapeoHelper.MapearDatosGeneralesDesdeMapas(info, catalogos);

        Assert.Equal(string.Empty, resultado.Nombres);
        Assert.Equal(string.Empty, resultado.Apellidos);
    }

    [Fact]
    public void MapearDatosGeneralesDesdeMapas_ConFechaNacimientoNull_DeberiaRetornarStringEmpty()
    {
        var info = new InfoClienteDominio { FechaNacimiento = null };
        var catalogos = CrearCatalogosParaInfoVacios();

        var resultado = InfoClienteMapeoHelper.MapearDatosGeneralesDesdeMapas(info, catalogos);

        Assert.Equal(string.Empty, resultado.FechaNacimiento);
    }

    #endregion

    #region ConstruirOpcionesSelectsDesdeCatalogos

    [Fact]
    public void ConstruirOpcionesSelectsDesdeCatalogos_ConCatalogosVacios_DeberiaRetornarOpcionesVaciasOGeneradas()
    {
        var catalogos = CrearCatalogosParaInfoVacios();

        var resultado = InfoClienteMapeoHelper.ConstruirOpcionesSelectsDesdeCatalogos(catalogos);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Provincias);
        Assert.NotNull(resultado.Ciudades);
        Assert.NotNull(resultado.Generos);
        Assert.NotNull(resultado.EstadosCiviles);
        Assert.NotNull(resultado.Paises);
        Assert.NotNull(resultado.Parroquias);
        Assert.Empty(resultado.Parroquias);
        Assert.NotNull(resultado.TiposTelefono);
        Assert.Equal(5, resultado.TiposTelefono.Count);
    }

    [Fact]
    public void ConstruirOpcionesSelectsDesdeCatalogos_ConMapasConGuids_DeberiaIncluirOpcionesFiltradasPorId()
    {
        var idProv = Guid.NewGuid();
        var catalogos = new InfoClienteCatalogosHelper.CatalogosParaInfo(
            new Dictionary<string, string> { [idProv.ToString()] = "Pichincha" },
            new Dictionary<string, string>(),
            new Dictionary<string, string>(),
            new Dictionary<string, string>(),
            new Dictionary<string, string>(),
            new Dictionary<string, string>(),
            new Dictionary<string, string>());

        var resultado = InfoClienteMapeoHelper.ConstruirOpcionesSelectsDesdeCatalogos(catalogos);

        Assert.NotNull(resultado.Provincias);
        Assert.Single(resultado.Provincias);
        Assert.Equal(idProv.ToString().ToLowerInvariant(), resultado.Provincias[0].Value);
        Assert.Equal("Pichincha", resultado.Provincias[0].Label);
    }

    [Fact]
    public void ConstruirOpcionesSelectsDesdeCatalogos_ConTiposContactoVaciosTrasFiltro_DeberiaUsarMapearMapaAOpciones()
    {
        var catalogos = new InfoClienteCatalogosHelper.CatalogosParaInfo(
            new Dictionary<string, string>(),
            new Dictionary<string, string>(),
            new Dictionary<string, string>(),
            new Dictionary<string, string>(),
            new Dictionary<string, string>(),
            new Dictionary<string, string>(),
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["TEL"] = "Teléfono" });

        var resultado = InfoClienteMapeoHelper.ConstruirOpcionesSelectsDesdeCatalogos(catalogos);

        Assert.NotNull(resultado.TiposContacto);
        Assert.Contains(resultado.TiposContacto, o => o.Label == "Teléfono");
    }

    #endregion

    #region MapearDireccionADto

    [Fact]
    public void MapearDireccionADto_Null_DeberiaRetornarDtoVacio()
    {
        var resultado = InfoClienteMapeoHelper.MapearDireccionADto(null);

        Assert.NotNull(resultado);
        Assert.Equal(string.Empty, resultado.CallePrincipal);
        Assert.Equal(string.Empty, resultado.CalleSecundaria);
        Assert.Equal(string.Empty, resultado.NumeroCasa);
        Assert.Equal(string.Empty, resultado.Sector);
        Assert.Equal(string.Empty, resultado.Referencia);
        Assert.Equal(string.Empty, resultado.Parroquia);
    }

    [Fact]
    public void MapearDireccionADto_ConDireccionCompleta_DeberiaMapearTodasLasPropiedades()
    {
        var direccion = new DireccionDominio
        {
            CallePrincipal = "Av. Principal",
            CalleSecundaria = "y Secundaria",
            NumeroCasa = "123",
            Sector = "Centro",
            Referencia = "Frente al parque",
            Parroquia = "Atahualpa"
        };

        var resultado = InfoClienteMapeoHelper.MapearDireccionADto(direccion);

        Assert.Equal("Av. Principal", resultado.CallePrincipal);
        Assert.Equal("y Secundaria", resultado.CalleSecundaria);
        Assert.Equal("123", resultado.NumeroCasa);
        Assert.Equal("Centro", resultado.Sector);
        Assert.Equal("Frente al parque", resultado.Referencia);
        Assert.Equal("Atahualpa", resultado.Parroquia);
    }

    [Fact]
    public void MapearDireccionADto_ConPropiedadesNull_DeberiaUsarStringEmpty()
    {
        var direccion = new DireccionDominio
        {
            CallePrincipal = "Calle",
            CalleSecundaria = null,
            Referencia = null
        };

        var resultado = InfoClienteMapeoHelper.MapearDireccionADto(direccion);

        Assert.Equal("Calle", resultado.CallePrincipal);
        Assert.Equal(string.Empty, resultado.CalleSecundaria);
        Assert.Equal(string.Empty, resultado.Referencia);
        Assert.Equal(string.Empty, resultado.Parroquia);
    }

    #endregion

    private static InfoClienteCatalogosHelper.CatalogosParaInfo CrearCatalogosParaInfoVacios()
    {
        return new InfoClienteCatalogosHelper.CatalogosParaInfo(
            new Dictionary<string, string>(),
            new Dictionary<string, string>(),
            new Dictionary<string, string>(),
            new Dictionary<string, string>(),
            new Dictionary<string, string>(),
            new Dictionary<string, string>(),
            new Dictionary<string, string>());
    }
}
