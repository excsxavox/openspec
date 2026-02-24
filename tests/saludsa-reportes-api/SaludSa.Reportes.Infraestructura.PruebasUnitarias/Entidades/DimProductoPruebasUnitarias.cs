using Reportes.Infraestructura.Entidades;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Entidades;

/// <summary>
/// Pruebas unitarias para <see cref="DimProducto"/>.
/// </summary>
public class DimProductoPruebasUnitarias
{
    [Fact]
    public void PropiedadesMapeadas_Asignacion_DeberiaConservarValores()
    {
        var entidad = new DimProducto
        {
            IdProducto = 1,
            Producto = "Producto Test",
            IdGrupoProducto = 10,
            FechaCarga = new DateTime(2025, 1, 1),
            IdEmpresa = 5,
            NombreEmpresa = "Empresa Test"
        };

        Assert.Equal((int?)1, entidad.IdProducto);
        Assert.Equal("Producto Test", entidad.Producto);
        Assert.Equal((short?)10, entidad.IdGrupoProducto);
        Assert.Equal((short?)5, entidad.IdEmpresa);
        Assert.Equal("Empresa Test", entidad.NombreEmpresa);
    }

    [Fact]
    public void IdSponsor_NotMapped_DeberiaReflejarIdEmpresa()
    {
        var entidad = new DimProducto { IdEmpresa = 7 };
        Assert.Equal((short?)7, entidad.IdSponsor);
        entidad.IdSponsor = 8;
        Assert.Equal((short?)8, entidad.IdEmpresa);
    }

    [Fact]
    public void Sponsor_NotMapped_DeberiaReflejarNombreEmpresa()
    {
        var entidad = new DimProducto { NombreEmpresa = "Sponsor A" };
        Assert.Equal("Sponsor A", entidad.Sponsor);
        entidad.Sponsor = "Sponsor B";
        Assert.Equal("Sponsor B", entidad.NombreEmpresa);
    }

    [Fact]
    public void PropiedadesNotMapped_Asignacion_DeberiaConservarValores()
    {
        var entidad = new DimProducto
        {
            CmpNombreGrupoProducto = "Grupo 1",
            IdPlanProducto = 20,
            PlanProducto = "Plan Premium"
        };
        Assert.Equal("Grupo 1", entidad.CmpNombreGrupoProducto);
        Assert.Equal((int?)20, entidad.IdPlanProducto);
        Assert.Equal("Plan Premium", entidad.PlanProducto);
    }
}
