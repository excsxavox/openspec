using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="DatosBienesAffinityHelper"/>.
/// </summary>
public class DatosBienesAffinityHelperPruebasUnitarias
{
    #region ConstruirDireccionDesdeInmueble

    [Fact]
    public void ConstruirDireccionDesdeInmueble_ConTodosLosCampos_DeberiaRetornarDireccionEnMayusculas()
    {
        var inmueble = new Inmueble
        {
            CallePrincipal = " av. principal ",
            CalleSecundaria = " y secundaria ",
            Sector = " sector "
        };

        var resultado = DatosBienesAffinityHelper.ConstruirDireccionDesdeInmueble(inmueble);

        Assert.Equal("AV. PRINCIPAL Y SECUNDARIA SECTOR", resultado);
    }

    [Fact]
    public void ConstruirDireccionDesdeInmueble_ConCamposVacios_DeberiaRetornarDireccionNoEspecificada()
    {
        var inmueble = new Inmueble
        {
            CallePrincipal = "",
            CalleSecundaria = null,
            Sector = "   "
        };

        var resultado = DatosBienesAffinityHelper.ConstruirDireccionDesdeInmueble(inmueble);

        Assert.Equal("DIRECCIÓN NO ESPECIFICADA", resultado);
    }

    [Fact]
    public void ConstruirDireccionDesdeInmueble_SoloCallePrincipal_DeberiaRetornarSoloEsaParte()
    {
        var inmueble = new Inmueble
        {
            CallePrincipal = "Calle 1",
            CalleSecundaria = null,
            Sector = null
        };

        var resultado = DatosBienesAffinityHelper.ConstruirDireccionDesdeInmueble(inmueble);

        Assert.Equal("CALLE 1", resultado);
    }

    #endregion

    #region DeterminarCoberturasYBienes

    [Fact]
    public void DeterminarCoberturasYBienes_ConDetalleEstructura_DeberiaMarcarTieneCoberturaEstructura()
    {
        var inmueble = new Inmueble { DetalleEstructura = "Detalle", IdCatTipoBien = "Otro" };
        var interviniente = CrearInterviniente(razonSocial: "Negocio SA");

        var (tieneCobertura, estructuraId, nombreNegocio) =
            DatosBienesAffinityHelper.DeterminarCoberturasYBienes(inmueble, interviniente);

        Assert.True(tieneCobertura);
        Assert.Equal(1, estructuraId);
        Assert.Equal("Negocio SA", nombreNegocio);
    }

    [Fact]
    public void DeterminarCoberturasYBienes_ConIdCatTipoBienEstructura_DeberiaMarcarTieneCoberturaEstructura()
    {
        var inmueble = new Inmueble { DetalleEstructura = null, IdCatTipoBien = "ESTRUCTURA" };
        var interviniente = CrearInterviniente(razonSocial: null);

        var (tieneCobertura, estructuraId, nombreNegocio) =
            DatosBienesAffinityHelper.DeterminarCoberturasYBienes(inmueble, interviniente);

        Assert.True(tieneCobertura);
        Assert.Equal(1, estructuraId);
        Assert.Null(nombreNegocio);
    }

    [Fact]
    public void DeterminarCoberturasYBienes_ConIdCatTipoBienEdificacion_DeberiaMarcarTieneCoberturaEstructura()
    {
        var inmueble = new Inmueble { IdCatTipoBien = "EDIFICACION" };
        var interviniente = CrearInterviniente(razonSocial: "Edificio");

        var (tieneCobertura, estructuraId, _) =
            DatosBienesAffinityHelper.DeterminarCoberturasYBienes(inmueble, interviniente);

        Assert.True(tieneCobertura);
        Assert.Equal(1, estructuraId);
    }

    [Fact]
    public void DeterminarCoberturasYBienes_SinCoberturaEstructura_DeberiaRetornarEstructuraIdNull()
    {
        var inmueble = new Inmueble { DetalleEstructura = null, IdCatTipoBien = "Inmueble" };
        var interviniente = CrearInterviniente(razonSocial: null);

        var (tieneCobertura, estructuraId, nombreNegocio) =
            DatosBienesAffinityHelper.DeterminarCoberturasYBienes(inmueble, interviniente);

        Assert.False(tieneCobertura);
        Assert.Null(estructuraId);
        Assert.Null(nombreNegocio);
    }

    #endregion

    #region ObtenerDatosTelefonoParaBienes

    [Fact]
    public void ObtenerDatosTelefonoParaBienes_ConCelular_DeberiaRetornarCelularYTipo1()
    {
        var interviniente = CrearInterviniente(celular: "0999999999", telefono: null);

        var (telefono, tipoTelefonoId) = DatosBienesAffinityHelper.ObtenerDatosTelefonoParaBienes(interviniente);

        Assert.Equal("0999999999", telefono);
        Assert.Equal(1, tipoTelefonoId);
    }

    [Fact]
    public void ObtenerDatosTelefonoParaBienes_ConTelefonoSinCelular_DeberiaRetornarTelefonoYTipo2()
    {
        var interviniente = CrearInterviniente(celular: null, telefono: "022333444");

        var (telefono, tipoTelefonoId) = DatosBienesAffinityHelper.ObtenerDatosTelefonoParaBienes(interviniente);

        Assert.Equal("022333444", telefono);
        Assert.Equal(2, tipoTelefonoId);
    }

    [Fact]
    public void ObtenerDatosTelefonoParaBienes_ConIntervinienteNull_DeberiaLanzarInvalidOperationException()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            DatosBienesAffinityHelper.ObtenerDatosTelefonoParaBienes(null!));

        Assert.Contains("interviniente", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ObtenerDatosTelefonoParaBienes_SinCelularNiTelefono_DeberiaLanzarInvalidOperationException()
    {
        var interviniente = CrearInterviniente(celular: null, telefono: null);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            DatosBienesAffinityHelper.ObtenerDatosTelefonoParaBienes(interviniente));

        Assert.Contains("teléfono", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    #endregion

    #region ConstruirDireccionCompleta

    [Fact]
    public void ConstruirDireccionCompleta_ConTodosLosCampos_DeberiaRetornarDireccionConSeparadorY()
    {
        var inmueble = new Inmueble
        {
            CallePrincipal = "Calle",
            NumeroCasa = "123",
            Sector = "Sector",
            CalleSecundaria = "Sec"
        };

        var resultado = DatosBienesAffinityHelper.ConstruirDireccionCompleta(inmueble);

        Assert.Equal("CALLE Y 123 Y SECTOR Y SEC", resultado);
    }

    [Fact]
    public void ConstruirDireccionCompleta_ConCamposVacios_DeberiaRetornarDireccionNoEspecificada()
    {
        var inmueble = new Inmueble
        {
            CallePrincipal = null,
            NumeroCasa = "",
            Sector = null,
            CalleSecundaria = null
        };

        var resultado = DatosBienesAffinityHelper.ConstruirDireccionCompleta(inmueble);

        Assert.Equal("DIRECCIÓN NO ESPECIFICADA", resultado);
    }

    #endregion

    #region ConstruirDireccionCompletaDesdeDto

    [Fact]
    public void ConstruirDireccionCompletaDesdeDto_ConValores_DeberiaRetornarDireccionFormateada()
    {
        var dto = new InmuebleDto(
            IdInmuebles: Guid.NewGuid(),
            IdVentas: Guid.NewGuid(),
            IdCatTipoBien: "TB",
            IdCatProvincia: "P",
            IdCatCiudad: "C",
            CallePrincipal: "Calle",
            CalleSecundaria: "Sec",
            Sector: "Sector",
            NombreConjunto: null,
            NumeroManzana: null,
            NumeroCasa: "10",
            Numeracion: null,
            AnioConstruccion: null,
            NumeroPisos: null,
            DistanciaMarMetros: null,
            EsRegionInsular: null,
            EsZonaUrbana: null,
            CumpleValidaciones: false,
            Observaciones: null,
            DetalleEstructura: null,
            Activo: true,
            FechaCreacion: null,
            FechaModificacion: null,
            FechaEliminacion: null,
            UsuarioCreacion: null,
            UsuarioModificacion: null,
            UsuarioEliminacion: null);

        var resultado = DatosBienesAffinityHelper.ConstruirDireccionCompletaDesdeDto(dto);

        Assert.Contains("CALLE", resultado);
        Assert.Contains("10", resultado);
        Assert.Contains("SECTOR", resultado);
        Assert.Contains("SEC", resultado);
    }

    #endregion

    #region NormalizarTexto

    [Fact]
    public void NormalizarTexto_ConTexto_DeberiaRetornarTrimYMayusculas()
    {
        var resultado = DatosBienesAffinityHelper.NormalizarTexto("  texto  ");

        Assert.Equal("TEXTO", resultado);
    }

    [Fact]
    public void NormalizarTexto_ConNull_DeberiaRetornarVacio()
    {
        var resultado = DatosBienesAffinityHelper.NormalizarTexto(null!);

        Assert.Equal(string.Empty, resultado);
    }

    [Fact]
    public void NormalizarTexto_ConSoloEspacios_DeberiaRetornarVacio()
    {
        var resultado = DatosBienesAffinityHelper.NormalizarTexto("   ");

        Assert.Equal(string.Empty, resultado);
    }

    #endregion

    #region SonDireccionesIguales

    [Fact]
    public void SonDireccionesIguales_ConMismaProvinciaCiudadCalleNumeroSector_DeberiaRetornarTrue()
    {
        var request = new InmuebleCompletoRequest(
            null, "TB", "P", "C", "Calle", "Sec", "Sector",
            null, null, "10", null, null, null, null, null, null, false, null, null);
        var inmueble = new Inmueble
        {
            IdCatProvincia = "P",
            IdCatCiudad = "C",
            CallePrincipal = "calle",
            NumeroCasa = "10",
            Sector = "sector"
        };

        var resultado = DatosBienesAffinityHelper.SonDireccionesIguales(request, inmueble);

        Assert.True(resultado);
    }

    [Fact]
    public void SonDireccionesIguales_ConDiferenteProvincia_DeberiaRetornarFalse()
    {
        var request = new InmuebleCompletoRequest(
            null, "TB", "P1", "C", "Calle", null, "", null, null, "10", null, null, null, null, null, null, false, null, null);
        var inmueble = new Inmueble
        {
            IdCatProvincia = "P2",
            IdCatCiudad = "C",
            CallePrincipal = "CALLE",
            NumeroCasa = "10",
            Sector = ""
        };

        var resultado = DatosBienesAffinityHelper.SonDireccionesIguales(request, inmueble);

        Assert.False(resultado);
    }

    [Fact]
    public void SonDireccionesIguales_ConSectorSoloEnUno_DeberiaRetornarTrue()
    {
        var request = new InmuebleCompletoRequest(
            null, "TB", "P", "C", "Calle", null, "", null, null, "10", null, null, null, null, null, null, false, null, null);
        var inmueble = new Inmueble
        {
            IdCatProvincia = "P",
            IdCatCiudad = "C",
            CallePrincipal = "CALLE",
            NumeroCasa = "10",
            Sector = ""
        };

        var resultado = DatosBienesAffinityHelper.SonDireccionesIguales(request, inmueble);

        Assert.True(resultado);
    }

    #endregion

    private static Interviniente CrearInterviniente(
        string? celular = "0999999999",
        string? telefono = "022333444",
        string? razonSocial = null)
    {
        var datos = new DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "CED",
            NumeroIdentificacion: "123",
            Nombres: "Test",
            Apellidos: "User",
            IdCatProvincia: null,
            IdCatCiudad: null,
            Direccion: "Calle",
            RazonSocial: razonSocial,
            NombreComercial: null,
            GiroNegocio: null,
            Telefono: telefono,
            CorreoElectronico: null,
            Celular: celular);
        return new Interviniente(datos, "test");
    }
}
