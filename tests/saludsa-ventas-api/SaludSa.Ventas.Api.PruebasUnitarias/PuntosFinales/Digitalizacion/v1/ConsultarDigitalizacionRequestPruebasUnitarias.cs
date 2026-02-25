using System.Text.Json;
using SaludSa.Ventas.Api.PuntosFinales.Digitalizacion.v1;

namespace SaludSa.Ventas.Api.PruebasUnitarias.PuntosFinales.Digitalizacion.v1;

/// <summary>
/// Pruebas unitarias para el record <see cref="ConsultarDigitalizacionRequest"/>.
/// </summary>
public class ConsultarDigitalizacionRequestPruebasUnitarias
{
    [Fact]
    public void ConsultarDigitalizacionRequest_ConValoresPorDefecto_DeberiaTenerPropiedadesNulas()
    {
        var request = new ConsultarDigitalizacionRequest();

        Assert.Null(request.Sponsor);
        Assert.Null(request.IdentificacionTitular);
        Assert.Null(request.Documentos);
        Assert.Null(request.Estados);
        Assert.Null(request.GruposProducto);
        Assert.Null(request.Productos);
        Assert.Null(request.Planes);
        Assert.Null(request.Zona);
        Assert.Null(request.Region);
        Assert.Null(request.Lugar);
        Assert.Null(request.FechaDesde);
        Assert.Null(request.FechaHasta);
        Assert.Null(request.FiltrosDinamicos);
    }

    [Fact]
    public void ConsultarDigitalizacionRequest_ConValoresCompletos_DeberiaReflejarPropiedades()
    {
        var fechaDesde = new DateTime(2025, 1, 1);
        var fechaHasta = new DateTime(2025, 12, 31);
        var request = new ConsultarDigitalizacionRequest(
            Sponsor: "sponsor-1",
            IdentificacionTitular: "1234567890",
            Documentos: "DOC",
            Estados: new List<string> { "ACT" },
            GruposProducto: new List<string> { "G1" },
            Productos: new List<string> { "P1" },
            Planes: new List<string> { "PLAN1" },
            Zona: "zona-guid",
            Region: "region-guid",
            Lugar: "lugar-guid",
            FechaDesde: fechaDesde,
            FechaHasta: fechaHasta);

        Assert.Equal("sponsor-1", request.Sponsor);
        Assert.Equal("1234567890", request.IdentificacionTitular);
        Assert.Equal("DOC", request.Documentos);
        Assert.Equal(fechaDesde, request.FechaDesde);
        Assert.Equal(fechaHasta, request.FechaHasta);
    }

    [Fact]
    public void ConsultarDigitalizacionRequest_FiltrosDinamicos_DeberiaPoderAsignarse()
    {
        var request = new ConsultarDigitalizacionRequest();
        request.FiltrosDinamicos = new Dictionary<string, JsonElement>();

        Assert.NotNull(request.FiltrosDinamicos);
        Assert.Empty(request.FiltrosDinamicos);
    }
}
using SaludSa.Ventas.Api.PuntosFinales.Digitalizacion.v1;

namespace SaludSa.Ventas.Api.PruebasUnitarias.PuntosFinales.Digitalizacion.v1;

/// <summary>
/// Pruebas unitarias para el record <see cref="ConsultarDigitalizacionRequest"/>.
/// Cubre la creación y propiedades para cobertura de código nuevo.
/// </summary>
public class ConsultarDigitalizacionRequestPruebasUnitarias
{
    [Fact]
    public void ConsultarDigitalizacionRequest_DeberiaCrearConValoresPorDefecto()
    {
        var request = new ConsultarDigitalizacionRequest();

        Assert.Null(request.Sponsor);
        Assert.Null(request.IdentificacionTitular);
        Assert.Null(request.Documentos);
        Assert.Null(request.Estados);
        Assert.Null(request.GruposProducto);
        Assert.Null(request.Productos);
        Assert.Null(request.Planes);
        Assert.Null(request.Zona);
        Assert.Null(request.Region);
        Assert.Null(request.Lugar);
        Assert.Null(request.FechaDesde);
        Assert.Null(request.FechaHasta);
        Assert.Null(request.FiltrosDinamicos);
    }

    [Fact]
    public void ConsultarDigitalizacionRequest_DeberiaReflejarPropiedadesAsignadas()
    {
        var fechaDesde = new DateTime(2024, 1, 1);
        var fechaHasta = new DateTime(2024, 12, 31);
        var request = new ConsultarDigitalizacionRequest(
            Sponsor: "sponsor-1",
            IdentificacionTitular: "1234567890",
            Documentos: "CEDULA",
            Estados: ["ACTIVO"],
            GruposProducto: ["G1"],
            Productos: ["P1"],
            Planes: ["PLAN1"],
            Zona: "a1b2c3d4-0000-0000-0000-000000000001",
            Region: null,
            Lugar: "e5f6g7h8-0000-0000-0000-000000000002",
            FechaDesde: fechaDesde,
            FechaHasta: fechaHasta);

        Assert.Equal("sponsor-1", request.Sponsor);
        Assert.Equal("1234567890", request.IdentificacionTitular);
        Assert.Equal("CEDULA", request.Documentos);
        Assert.Equal(["ACTIVO"], request.Estados);
        Assert.Equal(fechaDesde, request.FechaDesde);
        Assert.Equal(fechaHasta, request.FechaHasta);
    }
}
