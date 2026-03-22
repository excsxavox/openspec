using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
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
    public void ConstruirDireccionDesdeInmueble_ConTodosLosCampos_DeberiaUnirEnMayusculas()
    {
        var inmueble = new Inmueble
        {
            CallePrincipal = " Av. Principal ",
            CalleSecundaria = " y Secundaria ",
            Sector = " Centro "
        };
        var resultado = DatosBienesAffinityHelper.ConstruirDireccionDesdeInmueble(inmueble);
        Assert.Equal("AV. PRINCIPAL Y SECUNDARIA CENTRO S/N S/N", resultado);
    }

    [Fact]
    public void ConstruirDireccionDesdeInmueble_ConCamposVacios_DeberiaRetornarDireccionNoEspecificada()
    {
        var inmueble = new Inmueble();
        var resultado = DatosBienesAffinityHelper.ConstruirDireccionDesdeInmueble(inmueble);
        Assert.Equal("S/N S/N", resultado);
    }

    [Fact]
    public void ConstruirDireccionDesdeInmueble_SoloCallePrincipal_DeberiaRetornarSoloEsaParte()
    {
        var inmueble = new Inmueble { CallePrincipal = "Calle 1" };
        var resultado = DatosBienesAffinityHelper.ConstruirDireccionDesdeInmueble(inmueble);
        Assert.Equal("CALLE 1 S/N S/N", resultado);
    }

    #endregion

    #region ConstruirDireccionDesdeInmuebleParaFicha

    [Fact]
    public void ConstruirDireccionDesdeInmuebleParaFicha_ConVariosCampos_DeberiaUnirConComaSinForzarMayusculas()
    {
        var inmueble = new Inmueble
        {
            CallePrincipal = "Av. Naciones Unidas",
            CalleSecundaria = "E10-30",
            Sector = "Centro",
            NumeroCasa = "12",
            Numeracion = "Mz A",
        };
        var resultado = DatosBienesAffinityHelper.ConstruirDireccionDesdeInmuebleParaFicha(inmueble);
        Assert.Equal("Av. Naciones Unidas, E10-30, Centro, 12, Mz A", resultado);
    }

    [Fact]
    public void ConstruirDireccionDesdeInmuebleParaFicha_SinDatos_DeberiaRetornarSoloNumeracionPorDefecto()
    {
        var inmueble = new Inmueble();
        var resultado = DatosBienesAffinityHelper.ConstruirDireccionDesdeInmuebleParaFicha(inmueble);
        Assert.Equal("S/N, S/N", resultado);
    }

    #endregion

    #region ConstruirDireccionConPartes

    [Fact]
    public void ConstruirDireccionConPartes_ConTodosLosCampos_DeberiaRetornarFullYPartsEnMayusculas()
    {
        var inmueble = new Inmueble
        {
            CallePrincipal = " Av. Principal ",
            CalleSecundaria = " y Sec ",
            Sector = " Centro ",
            NombreConjunto = " Conjunto ",
            NumeroManzana = " M1 ",
            NumeroCasa = " 10 ",
            Numeracion = " N1 "
        };
        var resultado = DatosBienesAffinityHelper.ConstruirDireccionConPartes(inmueble);

        Assert.NotNull(resultado.Full);
        Assert.True(resultado.Full.Length > 0);
        Assert.Equal("AV. PRINCIPAL", resultado.CallePrincipal);
        Assert.Equal("Y SEC", resultado.CalleSecundaria);
        Assert.Equal("10", resultado.NumeroCasa);
        Assert.Equal("N1", resultado.Numeracion);
    }

    [Fact]
    public void ConstruirDireccionConPartes_ConNumeroCasaYNumeracionVacios_DeberiaRetornarSN()
    {
        var inmueble = new Inmueble
        {
            CallePrincipal = "Calle",
            NumeroCasa = "",
            Numeracion = null
        };
        var resultado = DatosBienesAffinityHelper.ConstruirDireccionConPartes(inmueble);

        Assert.Equal("S/N", resultado.NumeroCasa);
        Assert.Equal("S/N", resultado.Numeracion);
    }

    #endregion

    #region ConstruirDireccionAseguradaParaCertificado

    [Fact]
    public void ConstruirDireccionAseguradaParaCertificado_ConSoloPlaceholdersTipoCallePrincipalYSector_DeberiaRetornarDireccionNoEspecificada()
    {
        var inmueble = new Inmueble
        {
            CallePrincipal = "Calle Principal",
            NumeroCasa = "",
            Sector = "Sector",
            CalleSecundaria = ""
        };
        var paraCertificado = DatosBienesAffinityHelper.ConstruirDireccionAseguradaParaCertificado(inmueble);
        Assert.Equal("DIRECCIÓN NO ESPECIFICADA", paraCertificado);
    }

    [Fact]
    public void ConstruirDireccionAseguradaParaCertificado_ConPlaceholderCallePrincipalYSecundariaYSector_DeberiaRetornarDireccionNoEspecificada()
    {
        var inmueble = new Inmueble
        {
            CallePrincipal = "Calle Principal",
            NumeroCasa = "",
            Sector = "Secundaria",
            CalleSecundaria = "Sector"
        };
        var paraCertificado = DatosBienesAffinityHelper.ConstruirDireccionAseguradaParaCertificado(inmueble);
        Assert.Equal("DIRECCIÓN NO ESPECIFICADA", paraCertificado);
    }

    [Fact]
    public void ConstruirDireccionAseguradaParaCertificado_ConDireccionReal_DeberiaRetornarDireccionCompleta()
    {
        var inmueble = new Inmueble
        {
            CallePrincipal = "Av. 10 de Agosto",
            NumeroCasa = "123",
            Sector = "Norte",
            CalleSecundaria = "y Naciones Unidas"
        };
        var resultado = DatosBienesAffinityHelper.ConstruirDireccionAseguradaParaCertificado(inmueble);
        Assert.Equal("AV. 10 DE AGOSTO Y 123 Y NORTE Y Y NACIONES UNIDAS", resultado);
    }

    #endregion

    #region DeterminarCoberturasYBienes

    [Fact]
    public void DeterminarCoberturasYBienes_ConDetalleEstructura_DeberiaMarcarTieneCoberturaEstructura()
    {
        var inmueble = new Inmueble { DetalleEstructura = "Estructura de concreto" };
        var interviniente = CrearIntervinienteConRazonSocial("Mi Empresa S.A.");

        var (tieneCobertura, estructuraId, nombreNegocio) =
            DatosBienesAffinityHelper.DeterminarCoberturasYBienes(inmueble, interviniente);

        Assert.True(tieneCobertura);
        Assert.Equal(1, estructuraId);
        Assert.Equal("Mi Empresa S.A.", nombreNegocio);
    }

    [Fact]
    public void DeterminarCoberturasYBienes_SinRazonSocial_DeberiaRetornarNombreNegocioNull()
    {
        var inmueble = new Inmueble();
        var interviniente = CrearIntervinienteConRazonSocial(null);

        var (_, _, nombreNegocio) = DatosBienesAffinityHelper.DeterminarCoberturasYBienes(inmueble, interviniente);
        Assert.Null(nombreNegocio);
    }

    #endregion

    #region ObtenerDatosTelefonoParaBienes

    [Fact]
    public void ObtenerDatosTelefonoParaBienes_ConCelular_DeberiaRetornarCelularYTipo1()
    {
        var interviniente = CrearIntervinienteConTelefonos(celular: "0991234567", telefono: null);
        var (telefono, tipoId) = DatosBienesAffinityHelper.ObtenerDatosTelefonoParaBienes(interviniente);
        Assert.Equal("0991234567", telefono);
        Assert.Equal(1, tipoId);
    }

    [Fact]
    public void ObtenerDatosTelefonoParaBienes_SoloTelefono_DeberiaRetornarTelefonoYTipo2()
    {
        var interviniente = CrearIntervinienteConTelefonos(celular: null, telefono: "022345678");
        var (telefono, tipoId) = DatosBienesAffinityHelper.ObtenerDatosTelefonoParaBienes(interviniente);
        Assert.Equal("022345678", telefono);
        Assert.Equal(2, tipoId);
    }

    [Fact]
    public void ObtenerDatosTelefonoParaBienes_SinTelefonoNiCelular_DeberiaRetornarVacioYTipoPorDefecto()
    {
        var interviniente = CrearIntervinienteConTelefonos(celular: null, telefono: null);
        var (telefono, tipoId) = DatosBienesAffinityHelper.ObtenerDatosTelefonoParaBienes(interviniente);
        Assert.Equal(string.Empty, telefono);
        Assert.Equal(1, tipoId);
    }

    [Fact]
    public void ObtenerDatosTelefonoParaBienes_SinCelularNiCasa_ConTelefonoTrabajo_DeberiaRetornarTelefonoTrabajo()
    {
        var interviniente = CrearIntervinienteConTelefonos(celular: null, telefono: null);
        var (telefono, tipoId) = DatosBienesAffinityHelper.ObtenerDatosTelefonoParaBienes(interviniente, "0229876543");
        Assert.Equal("0229876543", telefono);
        Assert.Equal(2, tipoId);
    }

    #endregion

    #region ConstruirDireccionCompleta

    [Fact]
    public void ConstruirDireccionCompleta_ConTodosLosCampos_DeberiaUnirConSeparadorY()
    {
        var inmueble = new Inmueble
        {
            CallePrincipal = "Calle A",
            NumeroCasa = "123",
            Sector = "Sector 1",
            CalleSecundaria = "Entre B y C"
        };
        var resultado = DatosBienesAffinityHelper.ConstruirDireccionCompleta(inmueble);
        Assert.Equal("CALLE A Y 123 Y SECTOR 1 Y ENTRE B Y C", resultado);
    }

    [Fact]
    public void ConstruirDireccionCompleta_SinCampos_DeberiaRetornarDireccionNoEspecificada()
    {
        var inmueble = new Inmueble
        {
            CallePrincipal = "",
            NumeroCasa = "",
            Sector = "",
            CalleSecundaria = null
        };

        var resultado = DatosBienesAffinityHelper.ConstruirDireccionCompleta(inmueble);
        Assert.Equal("DIRECCIÓN NO ESPECIFICADA", resultado);
    }

    #endregion

    #region ConstruirDireccionCompletaDesdeDto

    [Fact]
    public void ConstruirDireccionCompletaDesdeDto_ConCampos_DeberiaUnirEnMayusculas()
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
        // Orden en helper: CallePrincipal, NumeroCasa, Sector, CalleSecundaria → " Y "
        Assert.Equal("CALLE Y 10 Y SECTOR Y SEC", resultado);
    }

    #endregion

    #region NormalizarTexto

    [Fact]
    public void NormalizarTexto_ConTexto_DeberiaRetornarMayusculasSinEspaciosExtra()
    {
        Assert.Equal("TEXTO", DatosBienesAffinityHelper.NormalizarTexto("  texto  "));
    }

    [Fact]
    public void NormalizarTexto_NullOVacio_DeberiaRetornarCadenaVacia()
    {
        Assert.Equal(string.Empty, DatosBienesAffinityHelper.NormalizarTexto(null!));
        Assert.Equal(string.Empty, DatosBienesAffinityHelper.NormalizarTexto(""));
        Assert.Equal(string.Empty, DatosBienesAffinityHelper.NormalizarTexto("   "));
    }

    #endregion

    #region SonDireccionesIguales

    [Fact]
    public void SonDireccionesIguales_ConMismosDatos_DeberiaRetornarTrue()
    {
        var request = new InmuebleCompletoRequest(
            IdInmuebles: null,
            IdCatTipoBien: "TIPO",
            IdCatProvincia: "PROV1",
            IdCatCiudad: "CIUDAD1",
            CallePrincipal: "Calle Principal",
            CalleSecundaria: "y Sec",
            Sector: "Sector A",
            NombreConjunto: null,
            NumeroManzana: null,
            NumeroCasa: "100",
            AnioConstruccion: null,
            NumeroPisos: null,
            DistanciaMarMetros: null,
            EsRegionInsular: null,
            EsZonaUrbana: null,
            CumpleValidaciones: false,
            Observaciones: null,
            DetalleEstructura: null);
        var inmueble = new Inmueble
        {
            IdCatProvincia = "PROV1",
            IdCatCiudad = "CIUDAD1",
            CallePrincipal = "CALLE PRINCIPAL",
            NumeroCasa = "100",
            Sector = "SECTOR A"
        };
        var resultado = DatosBienesAffinityHelper.SonDireccionesIguales(request, inmueble);
        Assert.True(resultado);
    }

    [Fact]
    public void SonDireccionesIguales_ConProvinciaDiferente_DeberiaRetornarFalse()
    {
        var request = new InmuebleCompletoRequest(
            IdInmuebles: null,
            IdCatTipoBien: "TIPO",
            IdCatProvincia: "PROV1",
            IdCatCiudad: "CIUDAD1",
            CallePrincipal: "Calle",
            CalleSecundaria: null,
            Sector: "Sector",
            NombreConjunto: null,
            NumeroManzana: null,
            NumeroCasa: "1",
            AnioConstruccion: null,
            NumeroPisos: null,
            DistanciaMarMetros: null,
            EsRegionInsular: null,
            EsZonaUrbana: null,
            CumpleValidaciones: false,
            Observaciones: null,
            DetalleEstructura: null);
        var inmueble = new Inmueble
        {
            IdCatProvincia = "PROV2",
            IdCatCiudad = "CIUDAD1",
            CallePrincipal = "CALLE",
            NumeroCasa = "1",
            Sector = "SECTOR"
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

    #region Helpers privados

    private static Interviniente CrearIntervinienteConRazonSocial(string? razonSocial)
    {
        var datos = new DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "CEDULA",
            NumeroIdentificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Perez",
            IdCatProvincia: null,
            IdCatCiudad: null,
            Direccion: "Calle 1",
            RazonSocial: razonSocial,
            NombreComercial: null,
            GiroNegocio: null,
            Telefono: "022345678",
            CorreoElectronico: "a@b.com",
            Celular: "0991234567");
        return new Interviniente(datos, "test");
    }

    private static Interviniente CrearIntervinienteConTelefonos(string? celular, string? telefono)
    {
        var datos = new DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "CEDULA",
            NumeroIdentificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Perez",
            IdCatProvincia: null,
            IdCatCiudad: null,
            Direccion: "Calle 1",
            RazonSocial: null,
            NombreComercial: null,
            GiroNegocio: null,
            Telefono: telefono ?? string.Empty,
            CorreoElectronico: "a@b.com",
            Celular: celular);
        return new Interviniente(datos, "test");
    }

    #endregion
}
