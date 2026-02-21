using SaludSa.Perfil.Core.Dominio.Entidades;
using PerfilEntidad = SaludSa.Perfil.Core.Dominio.Entidades.Perfil;

namespace SaludSa.Perfil.Core.PruebasUnitarias.Dominio.Entidades;

/// <summary>
/// Pruebas unitarias para <see cref="Perfil"/>.
/// </summary>
public class PerfilPruebasUnitarias
{
    [Fact]
    public void Constructor_ConDatosValidos_DeberiaCrearEntidad()
    {
        var perfil = new PerfilEntidad("COD", "Perfil", Guid.NewGuid(), "desc", "tester");

        Assert.Equal("COD", perfil.CodigoPerfil);
        Assert.Equal("Perfil", perfil.NombrePerfil);
        Assert.True(perfil.Activo);
    }

    [Fact]
    public void Actualizar_DeberiaActualizarPropiedades()
    {
        var companiaNueva = Guid.NewGuid();
        var perfil = new PerfilEntidad("COD", "Perfil", Guid.NewGuid(), "desc", "tester");

        perfil.Actualizar("Nuevo", companiaNueva, "nueva", "tester", 7);

        Assert.Equal("Nuevo", perfil.NombrePerfil);
        Assert.Equal("nueva", perfil.DescripcionPerfil);
        Assert.Equal(7, perfil.IdAffinity);
        Assert.Equal(companiaNueva, perfil.IdCompania);
    }

    [Fact]
    public void AsignarComponentes_DeberiaAgregarRelaciones()
    {
        var perfil = new PerfilEntidad("COD", "Perfil", Guid.NewGuid(), null, "tester");

        perfil.AsignarComponentes(
            new List<(Guid idComponenteUI, bool esVisible)>
            {
                (Guid.NewGuid(), true),
                (Guid.NewGuid(), false)
            },
            "tester");

        Assert.Equal(2, perfil.PerfilComponentesUI.Count);
    }

    [Fact]
    public void SincronizarComponentes_DeberiaActualizarCrearYDesactivar()
    {
        var perfil = new PerfilEntidad("COD", "Perfil", Guid.NewGuid(), null, "tester");
        var idExistente = Guid.NewGuid();
        var idQuitar = Guid.NewGuid();
        var idNuevo = Guid.NewGuid();

        perfil.AsignarComponentes(
            new List<(Guid idComponenteUI, bool esVisible)>
            {
                (idExistente, true),
                (idQuitar, true)
            },
            "tester");

        var existentes = perfil.PerfilComponentesUI.ToDictionary(x => x.IdComponenteUI);

        perfil.SincronizarComponentes(
            new List<(Guid idComponenteUI, bool esVisible)>
            {
                (idExistente, false),
                (idNuevo, true)
            },
            existentes,
            "tester");

        Assert.Equal(3, perfil.PerfilComponentesUI.Count);
        Assert.False(perfil.PerfilComponentesUI.First(x => x.IdComponenteUI == idExistente).EsVisible);
        Assert.True(perfil.PerfilComponentesUI.First(x => x.IdComponenteUI == idNuevo).Activo);
        Assert.False(perfil.PerfilComponentesUI.First(x => x.IdComponenteUI == idQuitar).Activo);
    }
}
