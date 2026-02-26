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
            Estados: ["ACTIVO"],
            GruposProducto: ["G1"],
            Productos: ["P1"],
            Planes: ["PLAN1"],
            Lugar: "e5f6g7h8-0000-0000-0000-000000000002",
            FechaDesde: fechaDesde,
            FechaHasta: fechaHasta);

        Assert.Equal("sponsor-1", solicitud.Sponsor);
        Assert.Equal("1234567890", solicitud.IdentificacionTitular);
        Assert.Equal(["ACTIVO"], solicitud.Estados);
        Assert.Equal("e5f6g7h8-0000-0000-0000-000000000002", solicitud.Lugar);
        Assert.Equal(fechaDesde, solicitud.FechaDesde);
        Assert.Equal(fechaHasta, solicitud.FechaHasta);
    }
}
