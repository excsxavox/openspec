using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Pruebas para <see cref="IncentivosPorVentasConsultaEtiquetasGeografiaHelper"/>.
/// </summary>
public class IncentivosPorVentasConsultaEtiquetasGeografiaHelperPruebasUnitarias
{
    [Fact]
    public void ResolverCiudadYDepartamentoDesdeSolicitud_RegionYZona_ProporcionaEtiquetas()
    {
        var solicitud = new ConsultarIncentivosPorAgenciaSolicitudDto
        {
            Region = new List<string> { "Quito" },
            Zona = new List<string> { "COMERCIAL - CALL CENTER" }
        };

        var (ciudad, departamento) = IncentivosPorVentasConsultaEtiquetasGeografiaHelper.ResolverCiudadYDepartamentoDesdeSolicitud(solicitud);

        Assert.Equal("Quito", ciudad);
        Assert.Equal("COMERCIAL - CALL CENTER", departamento);
    }

    [Fact]
    public void ResolverCiudadYDepartamentoDesdeSolicitud_SinZona_UsaAgenciaExcluyendoTodas()
    {
        var solicitud = new ConsultarIncentivosPorAgenciaSolicitudDto
        {
            Region = new List<string> { "Guayaquil" },
            Zona = new List<string>(),
            Agencia = new List<string> { "Todas", "SUC NORTE" }
        };

        var (ciudad, departamento) = IncentivosPorVentasConsultaEtiquetasGeografiaHelper.ResolverCiudadYDepartamentoDesdeSolicitud(solicitud);

        Assert.Equal("Guayaquil", ciudad);
        Assert.Equal("SUC NORTE", departamento);
    }

    [Fact]
    public void ResolverCiudadYDepartamentoDesdeSolicitud_Null_DevuelveVacios()
    {
        var (ciudad, departamento) = IncentivosPorVentasConsultaEtiquetasGeografiaHelper.ResolverCiudadYDepartamentoDesdeSolicitud(null);

        Assert.Equal(string.Empty, ciudad);
        Assert.Equal(string.Empty, departamento);
    }
}
