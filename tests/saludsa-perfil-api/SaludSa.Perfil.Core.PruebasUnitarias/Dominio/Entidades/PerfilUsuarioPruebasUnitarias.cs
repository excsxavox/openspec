using SaludSa.Perfil.Core.Dominio.Entidades;

namespace SaludSa.Perfil.Core.PruebasUnitarias.Dominio.Entidades;

/// <summary>
/// Pruebas unitarias para <see cref="PerfilUsuario"/>.
/// </summary>
public class PerfilUsuarioPruebasUnitarias
{
    [Fact]
    public void Constructor_ConDatosValidos_DeberiaCrearAsignacion()
    {
        var vigenteDesde = DateTime.UtcNow.AddDays(-1);
        var vigenteHasta = DateTime.UtcNow.AddDays(10);

        var entidad = new PerfilUsuario(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            vigenteDesde,
            vigenteHasta,
            "tester");

        Assert.Equal(vigenteDesde, entidad.VigenteDesde);
        Assert.Equal(vigenteHasta, entidad.VigenteHasta);
        Assert.True(entidad.Activo);
    }

    [Fact]
    public void EstaVigente_CuandoFechaDentroRango_DeberiaRetornarTrue()
    {
        var entidad = new PerfilUsuario(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow.AddDays(-1),
            DateTime.UtcNow.AddDays(1),
            "tester");

        var resultado = entidad.EstaVigente(DateTime.UtcNow);

        Assert.True(resultado);
    }

    [Fact]
    public void ActualizarVigencia_DeberiaActualizarFechas()
    {
        var entidad = new PerfilUsuario(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow.AddDays(-2),
            DateTime.UtcNow.AddDays(2),
            "tester");

        var nuevaDesde = DateTime.UtcNow.AddDays(-5);
        var nuevaHasta = DateTime.UtcNow.AddDays(5);
        entidad.ActualizarVigencia(nuevaDesde, nuevaHasta, "tester");

        Assert.Equal(nuevaDesde, entidad.VigenteDesde);
        Assert.Equal(nuevaHasta, entidad.VigenteHasta);
    }

    [Fact]
    public void EliminarYReactivar_DeberiaCambiarEstado()
    {
        var entidad = new PerfilUsuario(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            null,
            "tester");

        entidad.Eliminar("tester");
        Assert.False(entidad.Activo);

        entidad.Reactivar("tester");
        Assert.True(entidad.Activo);
    }
}
