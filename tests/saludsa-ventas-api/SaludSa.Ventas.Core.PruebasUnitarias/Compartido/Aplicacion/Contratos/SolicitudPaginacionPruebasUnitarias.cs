using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Compartido.Aplicacion.Contratos;

/// <summary>
/// Pruebas unitarias para <see cref="SolicitudPaginacion"/>.
/// </summary>
public class SolicitudPaginacionPruebasUnitarias
{
    [Fact]
    public void NumeroPagina_ValorPorDefecto_DeberiaSerUno()
    {
        var solicitud = new SolicitudPaginacion();
        Assert.Equal(1, solicitud.NumeroPagina);
    }

    [Fact]
    public void NumeroPagina_AsignarValorMenorAUno_DeberiaAjustarAUno()
    {
        var solicitud = new SolicitudPaginacion();
        solicitud.NumeroPagina = 0;
        Assert.Equal(1, solicitud.NumeroPagina);

        solicitud.NumeroPagina = -5;
        Assert.Equal(1, solicitud.NumeroPagina);
    }

    [Fact]
    public void NumeroPagina_AsignarValorMayorOIgualAUno_DeberiaConservarValor()
    {
        var solicitud = new SolicitudPaginacion();
        solicitud.NumeroPagina = 1;
        Assert.Equal(1, solicitud.NumeroPagina);

        solicitud.NumeroPagina = 10;
        Assert.Equal(10, solicitud.NumeroPagina);
    }

    [Fact]
    public void TamanoPagina_ValorPorDefecto_DeberiaSerDiez()
    {
        var solicitud = new SolicitudPaginacion();
        Assert.Equal(10, solicitud.TamanoPagina);
    }

    [Fact]
    public void TamanoPagina_AsignarValorMayorACien_DeberiaAjustarACien()
    {
        var solicitud = new SolicitudPaginacion();
        solicitud.TamanoPagina = 200;
        Assert.Equal(100, solicitud.TamanoPagina);

        solicitud.TamanoPagina = 101;
        Assert.Equal(100, solicitud.TamanoPagina);
    }

    [Fact]
    public void TamanoPagina_AsignarValorMenorAUno_DeberiaAjustarADiez()
    {
        var solicitud = new SolicitudPaginacion();
        solicitud.TamanoPagina = 0;
        Assert.Equal(10, solicitud.TamanoPagina);

        solicitud.TamanoPagina = -1;
        Assert.Equal(10, solicitud.TamanoPagina);
    }

    [Fact]
    public void TamanoPagina_AsignarValorEntreUnoYCien_DeberiaConservarValor()
    {
        var solicitud = new SolicitudPaginacion();
        solicitud.TamanoPagina = 1;
        Assert.Equal(1, solicitud.TamanoPagina);

        solicitud.TamanoPagina = 50;
        Assert.Equal(50, solicitud.TamanoPagina);

        solicitud.TamanoPagina = 100;
        Assert.Equal(100, solicitud.TamanoPagina);
    }

    [Fact]
    public void Saltar_ConNumeroPaginaUnoYTamanoDiez_DeberiaSerCero()
    {
        var solicitud = new SolicitudPaginacion();
        solicitud.NumeroPagina = 1;
        solicitud.TamanoPagina = 10;
        Assert.Equal(0, solicitud.Saltar);
    }

    [Fact]
    public void Saltar_ConNumeroPaginaDosYTamanoDiez_DeberiaSerDiez()
    {
        var solicitud = new SolicitudPaginacion();
        solicitud.NumeroPagina = 2;
        solicitud.TamanoPagina = 10;
        Assert.Equal(10, solicitud.Saltar);
    }

    [Fact]
    public void Saltar_ConNumeroPaginaTresYTamanoVeinticinco_DeberiaSerCincuenta()
    {
        var solicitud = new SolicitudPaginacion();
        solicitud.NumeroPagina = 3;
        solicitud.TamanoPagina = 25;
        Assert.Equal(50, solicitud.Saltar);
    }

    [Fact]
    public void CampoOrden_DireccionOrden_TerminoBusqueda_DeberianPermitirAsignacion()
    {
        var solicitud = new SolicitudPaginacion();
        solicitud.CampoOrden = "Nombre";
        solicitud.DireccionOrden = "desc";
        solicitud.TerminoBusqueda = "texto";

        Assert.Equal("Nombre", solicitud.CampoOrden);
        Assert.Equal("desc", solicitud.DireccionOrden);
        Assert.Equal("texto", solicitud.TerminoBusqueda);
    }

    [Fact]
    public void DireccionOrden_ValorPorDefecto_DeberiaSerAsc()
    {
        var solicitud = new SolicitudPaginacion();
        Assert.Equal("asc", solicitud.DireccionOrden);
    }
}
