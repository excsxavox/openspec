using System.Text.Json;
using Reportes.Aplicacion.Contratos;
using Reportes.Infraestructura.Servicios;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="VentasIncentivosExportacionSolicitudFabrica"/>.
/// </summary>
public class VentasIncentivosExportacionSolicitudFabricaPruebasUnitarias
{
    [Fact]
    public void CrearDesdeFiltros_ConJsonNoObjeto_DeberiaRetornarSolicitudVaciaSinCodigoNiCompania()
    {
        var filtros = JsonSerializer.SerializeToElement(new[] { 1, 2 });
        var solicitud = VentasIncentivosExportacionSolicitudFabrica.CrearDesdeFiltros(filtros, "CodigoDefecto");

        Assert.Equal(string.Empty, solicitud.CompaniaId);
        Assert.Equal(string.Empty, solicitud.CodigoIncentivo);
    }

    [Fact]
    public void CrearDesdeFiltros_ConObjetoCompleto_DeberiaMapearCamposYListas()
    {
        var filtros = JsonSerializer.SerializeToElement(new Dictionary<string, object?>
        {
            ["companiaId"] = "10",
            ["codigoIncentivo"] = "MiCodigo",
            ["fechaInicio"] = "2024-01-15T00:00:00Z",
            ["idTenant"] = "t1",
            ["codigoPerfil"] = "P1",
            ["vendedores"] = new[] { "a", "b" },
            ["idLugar"] = new object[] { 1, 2 }
        });

        var solicitud = VentasIncentivosExportacionSolicitudFabrica.CrearDesdeFiltros(filtros, "Defecto");

        Assert.Equal("10", solicitud.CompaniaId);
        Assert.Equal("MiCodigo", solicitud.CodigoIncentivo);
        Assert.Equal("t1", solicitud.IdTenant);
        Assert.Equal("P1", solicitud.CodigoPerfil);
        Assert.Equal(2, solicitud.Vendedores.Count);
        Assert.Contains("a", solicitud.Vendedores);
        Assert.Equal(2, solicitud.IdLugar.Count);
    }

    [Fact]
    public void ClonarBaseSinPersonas_DeberiaCopiarCamposComunesYLugares()
    {
        var origen = new IncentivosPuntosExportacionCabeceraSolicitud
        {
            CompaniaId = "1",
            CodigoIncentivo = "C",
            FechaInicioIso = "a",
            FechaFinIso = "b",
            IdTenant = "t",
            CodigoPerfil = "p"
        };
        origen.IdLugar.Add("99");
        origen.Vendedores.Add("v");

        var clon = VentasIncentivosExportacionSolicitudFabrica.ClonarBaseSinPersonas(origen);

        Assert.Equal(origen.CompaniaId, clon.CompaniaId);
        Assert.Equal(origen.CodigoIncentivo, clon.CodigoIncentivo);
        Assert.Single(clon.IdLugar);
        Assert.Equal("99", clon.IdLugar[0]);
        Assert.Empty(clon.Vendedores);
        Assert.Empty(clon.Gerentes);
    }

    [Fact]
    public void DebeUsarGerentesParaDetallePorPersona_ConCodigoPerfilQueIncluyeGerente_DeberiaSerVerdadero()
    {
        var s = new IncentivosPuntosExportacionCabeceraSolicitud { CodigoPerfil = "GERENTE, COMISIONA" };

        Assert.True(VentasIncentivosExportacionSolicitudFabrica.DebeUsarGerentesParaDetallePorPersona(s));
    }

    [Fact]
    public void DebeUsarGerentesParaDetallePorPersona_ConCodigoPerfilGerenteMinusculas_DeberiaSerVerdadero()
    {
        var s = new IncentivosPuntosExportacionCabeceraSolicitud { CodigoPerfil = "gerente regional" };

        Assert.True(VentasIncentivosExportacionSolicitudFabrica.DebeUsarGerentesParaDetallePorPersona(s));
    }

    [Fact]
    public void DebeUsarGerentesParaDetallePorPersona_ConCodigoPerfilVendedor_DeberiaSerFalso()
    {
        var s = new IncentivosPuntosExportacionCabeceraSolicitud { CodigoPerfil = "VENDEDOR" };

        Assert.False(VentasIncentivosExportacionSolicitudFabrica.DebeUsarGerentesParaDetallePorPersona(s));
    }

    [Fact]
    public void DebeUsarGerentesParaDetallePorPersona_ConCodigoPerfilVacio_DeberiaSerFalso()
    {
        var s = new IncentivosPuntosExportacionCabeceraSolicitud();

        Assert.False(VentasIncentivosExportacionSolicitudFabrica.DebeUsarGerentesParaDetallePorPersona(s));
    }
}
