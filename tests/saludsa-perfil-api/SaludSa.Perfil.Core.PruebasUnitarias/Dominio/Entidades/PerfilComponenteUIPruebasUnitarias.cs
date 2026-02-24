using SaludSa.Perfil.Core.Dominio.Entidades;

namespace SaludSa.Perfil.Core.PruebasUnitarias.Dominio.Entidades;

/// <summary>
/// Pruebas unitarias para <see cref="PerfilComponenteUI"/>.
/// </summary>
public class PerfilComponenteUIPruebasUnitarias
{
    [Fact]
    public void Constructor_ConDatosValidos_DeberiaCrearRelacion()
    {
        var relacion = new PerfilComponenteUI(Guid.NewGuid(), Guid.NewGuid(), true, "tester");

        Assert.True(relacion.EsVisible);
        Assert.True(relacion.Activo);
    }

    [Fact]
    public void ActualizarVisibilidad_DeberiaCambiarValor()
    {
        var relacion = new PerfilComponenteUI(Guid.NewGuid(), Guid.NewGuid(), true, "tester");

        relacion.ActualizarVisibilidad(false, "tester");

        Assert.False(relacion.EsVisible);
    }

    [Fact]
    public void EliminarYReactivar_DeberiaCambiarEstadoActivo()
    {
        var relacion = new PerfilComponenteUI(Guid.NewGuid(), Guid.NewGuid(), true, "tester");

        relacion.Eliminar("tester");
        Assert.False(relacion.Activo);

        relacion.Reactivar("tester");
        Assert.True(relacion.Activo);
    }
}
