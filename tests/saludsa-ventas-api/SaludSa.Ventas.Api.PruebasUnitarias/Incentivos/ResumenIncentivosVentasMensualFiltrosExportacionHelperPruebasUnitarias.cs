using SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

namespace SaludSa.Ventas.Api.PruebasUnitarias.Incentivos;

/// <summary>
/// Pruebas para <see cref="ResumenIncentivosVentasMensualFiltrosExportacionHelper"/>.
/// </summary>
public class ResumenIncentivosVentasMensualFiltrosExportacionHelperPruebasUnitarias
{
    [Fact]
    public void Construir_ConSolicitudMinima_DeberiaIncluirFechasYClavesOpcionalesCuandoAplican()
    {
        var solicitud = new ConsultarResumenIncentivosVentasMensualRequest
        {
            IdCompania = "11111111-1111-1111-1111-111111111111",
            FechaInicio = new DateTime(2024, 3, 1),
            FechaFin = new DateTime(2024, 3, 31),
            CodigoPerfil = "PERFIL_X",
            Vendedores = [Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee")]
        };

        var d = ResumenIncentivosVentasMensualFiltrosExportacionHelper.Construir(solicitud);

        Assert.Equal("11111111-1111-1111-1111-111111111111", d["Id compañía"]);
        Assert.Contains("2024", d["Fecha inicio"]);
        Assert.Contains("2024", d["Fecha fin"]);
        Assert.Equal("PERFIL_X", d["Código perfil"]);
        Assert.Contains("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee", d["Vendedores"]);
        Assert.False(d.ContainsKey("Gerentes"));
    }
}
