using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Digitalizacion.Aplicacion.Contratos;

/// <summary>
/// Pruebas unitarias para el record <see cref="ConsultarDigitalizacionSolicitud"/>.
/// </summary>
public class ConsultarDigitalizacionSolicitudPruebasUnitarias
{
    [Fact]
    public void ConsultarDigitalizacionSolicitud_ConValoresPorDefecto_DeberiaTenerPropiedadesNulas()
    {
        var solicitud = new ConsultarDigitalizacionSolicitud();

        Assert.Null(solicitud.Sponsor);
        Assert.Null(solicitud.IdentificacionTitular);
        Assert.Null(solicitud.Estados);
        Assert.Null(solicitud.GruposProducto);
        Assert.Null(solicitud.Productos);
        Assert.Null(solicitud.Planes);
        Assert.Null(solicitud.Zona);
        Assert.Null(solicitud.Region);
        Assert.Null(solicitud.Lugar);
        Assert.Null(solicitud.FechaDesde);
        Assert.Null(solicitud.FechaHasta);
    }

    [Fact]
    public void ConsultarDigitalizacionSolicitud_ConValoresCompletos_DeberiaReflejarPropiedades()
    {
        var fechaDesde = new DateTime(2025, 1, 1);
        var fechaHasta = new DateTime(2025, 12, 31);
        var estados = new List<string> { "ACT", "ANU" };
        var solicitud = new ConsultarDigitalizacionSolicitud(
            Sponsor: "sponsor-1",
            IdentificacionTitular: "1234567890",
            Estados: estados,
            GruposProducto: new List<string> { "G1" },
            Productos: new List<string> { "P1" },
            Planes: new List<string> { "PLAN1" },
            Zona: "zona-guid",
            Region: "region-guid",
            Lugar: "lugar-guid",
            FechaDesde: fechaDesde,
            FechaHasta: fechaHasta);

        Assert.Equal("sponsor-1", solicitud.Sponsor);
        Assert.Equal("1234567890", solicitud.IdentificacionTitular);
        Assert.Equal(estados, solicitud.Estados);
        Assert.Equal(fechaDesde, solicitud.FechaDesde);
        Assert.Equal(fechaHasta, solicitud.FechaHasta);
    }
}
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Digitalizacion.Aplicacion.Contratos;

/// <summary>
/// Pruebas unitarias para el record <see cref="ConsultarDigitalizacionSolicitud"/>.
/// Cubre la creación y propiedades para cobertura de código nuevo.
/// </summary>
public class ConsultarDigitalizacionSolicitudPruebasUnitarias
{
    [Fact]
    public void ConsultarDigitalizacionSolicitud_DeberiaCrearConValoresPorDefecto()
    {
        var solicitud = new ConsultarDigitalizacionSolicitud();

        Assert.Null(solicitud.Sponsor);
        Assert.Null(solicitud.IdentificacionTitular);
        Assert.Null(solicitud.Estados);
        Assert.Null(solicitud.GruposProducto);
        Assert.Null(solicitud.Productos);
        Assert.Null(solicitud.Planes);
        Assert.Null(solicitud.Zona);
        Assert.Null(solicitud.Region);
        Assert.Null(solicitud.Lugar);
        Assert.Null(solicitud.FechaDesde);
        Assert.Null(solicitud.FechaHasta);
    }

    [Fact]
    public void ConsultarDigitalizacionSolicitud_DeberiaReflejarPropiedadesAsignadas()
    {
        var fechaDesde = new DateTime(2024, 1, 1);
        var fechaHasta = new DateTime(2024, 12, 31);
        var solicitud = new ConsultarDigitalizacionSolicitud(
            Sponsor: "sponsor-1",
            IdentificacionTitular: "1234567890",
            Estados: ["ACTIVO"],
            GruposProducto: ["G1"],
            Productos: ["P1"],
            Planes: ["PLAN1"],
            Zona: "a1b2c3d4-0000-0000-0000-000000000001",
            Region: null,
            Lugar: "e5f6g7h8-0000-0000-0000-000000000002",
            FechaDesde: fechaDesde,
            FechaHasta: fechaHasta);

        Assert.Equal("sponsor-1", solicitud.Sponsor);
        Assert.Equal("1234567890", solicitud.IdentificacionTitular);
        Assert.Equal(["ACTIVO"], solicitud.Estados);
        Assert.Equal("a1b2c3d4-0000-0000-0000-000000000001", solicitud.Zona);
        Assert.Equal("e5f6g7h8-0000-0000-0000-000000000002", solicitud.Lugar);
        Assert.Equal(fechaDesde, solicitud.FechaDesde);
        Assert.Equal(fechaHasta, solicitud.FechaHasta);
    }
}
