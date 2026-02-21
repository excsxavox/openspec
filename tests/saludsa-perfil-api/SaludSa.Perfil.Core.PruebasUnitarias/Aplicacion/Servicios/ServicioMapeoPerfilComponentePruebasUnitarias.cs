using SaludSa.Perfil.Core.Aplicacion.Servicios;
using SaludSa.Perfil.Core.Dominio.Entidades;
using SaludSa.Perfil.Core.Dominio.ValueObjects;

namespace SaludSa.Perfil.Core.PruebasUnitarias.Aplicacion.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioMapeoPerfilComponente"/>.
/// </summary>
public class ServicioMapeoPerfilComponentePruebasUnitarias
{
    [Fact]
    public void Mapear_ConDatosValidos_DeberiaMapearPropiedades()
    {
        var idComponente = Guid.NewGuid();
        var relacion = new PerfilComponenteUI(Guid.NewGuid(), idComponente, true, "tester");
        var componente = new ComponenteMenuVO(
            idComponente,
            "COD",
            "Nombre",
            "icon",
            "/ruta",
            1,
            true,
            true,
            null);

        var resultado = ServicioMapeoPerfilComponente.Mapear(componente, relacion);

        Assert.Equal(idComponente, resultado.IdComponenteUI);
        Assert.Equal("COD", resultado.CodigoComponente);
        Assert.True(resultado.EsVisiblePerfil);
    }

    [Fact]
    public void Mapear_ConComponenteNull_DeberiaLanzarArgumentNullException()
    {
        var relacion = new PerfilComponenteUI(Guid.NewGuid(), Guid.NewGuid(), true, "tester");

        Assert.Throws<ArgumentNullException>(() =>
            ServicioMapeoPerfilComponente.Mapear(null!, relacion));
    }

    [Fact]
    public void MapearLista_ConDatosMixtos_DeberiaMapearSoloRelacionesConComponente()
    {
        var servicio = new ServicioMapeoPerfilComponente();
        var idValido = Guid.NewGuid();
        var idSinComponente = Guid.NewGuid();

        var componentes = new List<ComponenteMenuVO>
        {
            new(idValido, "COD", "Nombre", null, null, 1, true, true, null)
        };

        var relaciones = new List<PerfilComponenteUI>
        {
            new(Guid.NewGuid(), idValido, true, "tester"),
            new(Guid.NewGuid(), idSinComponente, true, "tester")
        };

        var resultado = servicio.MapearLista(componentes, relaciones);

        Assert.Single(resultado);
        Assert.Equal(idValido, resultado[0].IdComponenteUI);
    }
}
