using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas;

/// <summary>
/// Pruebas unitarias para <see cref="ContextoZonaUsuarioDto"/>.
/// </summary>
public class ContextoZonaUsuarioDtoPruebasUnitarias
{
    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaCrearInstanciaConValores()
    {
        var idZona = Guid.NewGuid();
        var idsZonasVisibles = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() }.AsReadOnly();

        var dto = new ContextoZonaUsuarioDto(idZona, EsUltimoNivel: true, idsZonasVisibles);

        Assert.Equal(idZona, dto.IdZona);
        Assert.True(dto.EsUltimoNivel);
        Assert.Equal(2, dto.IdsZonasVisibles.Count);
        Assert.Equal(idsZonasVisibles, dto.IdsZonasVisibles);
    }

    [Fact]
    public void Constructor_ConEsUltimoNivelFalse_DeberiaReflejarValor()
    {
        var idZona = Guid.NewGuid();
        var dto = new ContextoZonaUsuarioDto(idZona, EsUltimoNivel: false, new List<Guid>().AsReadOnly());

        Assert.False(dto.EsUltimoNivel);
    }

    [Fact]
    public void Constructor_ConListaZonasVisiblesVacia_DeberiaPermitirListaVacia()
    {
        var idZona = Guid.NewGuid();
        var dto = new ContextoZonaUsuarioDto(idZona, EsUltimoNivel: true, Array.Empty<Guid>().ToList().AsReadOnly());

        Assert.NotNull(dto.IdsZonasVisibles);
        Assert.Equal(0, dto.IdsZonasVisibles.Count);
    }
}
