using SaludSa.Ventas.Core.Cliente.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para IntervinienteNombreHelper.
/// </summary>
public class IntervinienteNombreHelperPruebasUnitarias
{
    #region ConstruirNombreCompleto

    [Fact]
    public void ConstruirNombreCompleto_ConIntervinienteNull_DeberiaRetornarSinNombre()
    {
        var resultado = IntervinienteNombreHelper.ConstruirNombreCompleto(null);

        Assert.Equal("Sin nombre", resultado);
    }

    [Fact]
    public void ConstruirNombreCompleto_ConRazonSocial_DeberiaRetornarRazonSocial()
    {
        var interviniente = CrearIntervinienteEmpresa(razonSocial: "Empresa Test S.A.");

        var resultado = IntervinienteNombreHelper.ConstruirNombreCompleto(interviniente);

        Assert.Equal("Empresa Test S.A.", resultado);
    }

    [Fact]
    public void ConstruirNombreCompleto_ConNombresYApellidos_DeberiaRetornarNombreCompleto()
    {
        var interviniente = CrearIntervinienteNatural(nombres: "Juan", apellidos: "Perez");

        var resultado = IntervinienteNombreHelper.ConstruirNombreCompleto(interviniente);

        Assert.Equal("Juan Perez", resultado);
    }

    [Fact]
    public void ConstruirNombreCompleto_ConSoloNombres_DeberiaRetornarSoloNombres()
    {
        var interviniente = CrearIntervinienteNatural(nombres: "Maria", apellidos: null);

        var resultado = IntervinienteNombreHelper.ConstruirNombreCompleto(interviniente);

        Assert.Equal("Maria", resultado);
    }

    [Fact]
    public void ConstruirNombreCompleto_ConSoloApellidos_DeberiaRetornarSoloApellidos()
    {
        var interviniente = CrearIntervinienteNatural(nombres: null, apellidos: "Gomez");

        var resultado = IntervinienteNombreHelper.ConstruirNombreCompleto(interviniente);

        Assert.Equal("Gomez", resultado);
    }

    [Fact]
    public void ConstruirNombreCompleto_ConRazonSocialYNombres_DeberiaRetornarRazonSocial()
    {
        var interviniente = CrearIntervinienteEmpresa(
            razonSocial: "Empresa Test S.A.",
            nombres: "Juan",
            apellidos: "Perez");

        var resultado = IntervinienteNombreHelper.ConstruirNombreCompleto(interviniente);

        Assert.Equal("Empresa Test S.A.", resultado);
    }

    [Fact]
    public void ConstruirNombreCompleto_SinNombresSinRazonSocial_DeberiaRetornarSinNombre()
    {
        var interviniente = CrearIntervinienteNatural(nombres: null, apellidos: null);

        var resultado = IntervinienteNombreHelper.ConstruirNombreCompleto(interviniente);

        Assert.Equal("Sin nombre", resultado);
    }

    [Fact]
    public void ConstruirNombreCompleto_ConEspaciosEnBlanco_DeberiaRetornarSinNombre()
    {
        var interviniente = CrearIntervinienteNatural(nombres: "   ", apellidos: "   ");

        var resultado = IntervinienteNombreHelper.ConstruirNombreCompleto(interviniente);

        Assert.Equal("Sin nombre", resultado);
    }

    #endregion

    #region Helpers

    private static Interviniente CrearIntervinienteNatural(
        string? nombres = null,
        string? apellidos = null,
        string? razonSocial = null)
    {
        var datos = new DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "CEDULA",
            NumeroIdentificacion: "1234567890",
            Nombres: nombres,
            Apellidos: apellidos,
            IdCatProvincia: "PICHINCHA",
            IdCatCiudad: "QUITO",
            Direccion: "Av. Test",
            RazonSocial: razonSocial);

        return new Interviniente(datos, "test");
    }

    private static Interviniente CrearIntervinienteEmpresa(
        string razonSocial,
        string? nombres = null,
        string? apellidos = null)
    {
        var datos = new DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "RUC",
            NumeroIdentificacion: "1790099999001",
            Nombres: nombres,
            Apellidos: apellidos,
            IdCatProvincia: "PICHINCHA",
            IdCatCiudad: "QUITO",
            Direccion: "Av. Test",
            RazonSocial: razonSocial);

        return new Interviniente(datos, "test");
    }

    #endregion
}
