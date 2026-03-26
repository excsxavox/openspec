using SaludSa.IncentivoFunction.Domain.Entidades;

namespace SaludSa.IncentivoFunction.Application.PruebasUnitarias.Dominio.Entidades;

/// <summary>
/// Pruebas unitarias para <see cref="FiltroVentasResumen"/>.
/// </summary>
public class FiltroVentasResumenPruebasUnitarias
{
    [Fact]
    public void Constructor_ConIdCompaniaVacio_DeberiaLanzarArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            new FiltroVentasResumen(
                Guid.Empty,
                new DateTime(2025, 1, 1),
                new DateTime(2025, 12, 31)));

        Assert.StartsWith("IdCompania es requerido.", ex.Message);
        Assert.Equal("idCompania", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConFechaInicioMayorOIgualQueFechaFin_DeberiaLanzarArgumentException()
    {
        var idCompania = Guid.NewGuid();
        var fecha = new DateTime(2025, 6, 15);

        var ex = Assert.Throws<ArgumentException>(() =>
            new FiltroVentasResumen(idCompania, fecha, fecha));

        Assert.Contains("FechaInicio debe ser anterior a FechaFin", ex.Message);
    }

    [Fact]
    public void Constructor_ConFechaInicioPosteriorAFechaFin_DeberiaLanzarArgumentException()
    {
        var idCompania = Guid.NewGuid();

        var ex = Assert.Throws<ArgumentException>(() =>
            new FiltroVentasResumen(
                idCompania,
                new DateTime(2025, 12, 1),
                new DateTime(2025, 1, 1)));

        Assert.Contains("FechaInicio debe ser anterior a FechaFin", ex.Message);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInicializarPropiedades()
    {
        var idCompania = Guid.NewGuid();
        var fechaInicio = new DateTime(2025, 1, 1);
        var fechaFin = new DateTime(2025, 12, 31);

        var filtro = new FiltroVentasResumen(idCompania, fechaInicio, fechaFin);

        Assert.Equal(idCompania, filtro.IdCompania);
        Assert.Equal(fechaInicio, filtro.FechaInicio);
        Assert.Equal(fechaFin, filtro.FechaFin);
        Assert.Null(filtro.IdsVendedores);
        Assert.Null(filtro.IdsLugares);
        Assert.NotNull(filtro.Parametros);
        Assert.Empty(filtro.Parametros);
    }

    [Fact]
    public void Constructor_ConIdsVendedores_DeberiaFiltrarGuidsVacios()
    {
        var idCompania = Guid.NewGuid();
        var idValido = Guid.NewGuid();

        var filtro = new FiltroVentasResumen(
            idCompania,
            new DateTime(2025, 1, 1),
            new DateTime(2025, 12, 31),
            idsVendedores: new[] { idValido, Guid.Empty, idValido });

        Assert.NotNull(filtro.IdsVendedores);
        Assert.Equal(2, filtro.IdsVendedores.Count);
        Assert.All(filtro.IdsVendedores, id => Assert.NotEqual(Guid.Empty, id));
    }

    [Fact]
    public void Constructor_ConIdsLugares_DeberiaFiltrarGuidsVacios()
    {
        var idCompania = Guid.NewGuid();
        var idValido = Guid.NewGuid();

        var filtro = new FiltroVentasResumen(
            idCompania,
            new DateTime(2025, 1, 1),
            new DateTime(2025, 12, 31),
            idsLugares: new[] { Guid.Empty, idValido });

        Assert.NotNull(filtro.IdsLugares);
        Assert.Single(filtro.IdsLugares);
        Assert.Equal(idValido, filtro.IdsLugares[0]);
    }

    [Fact]
    public void Constructor_ConParametrosIncentivo_DeberiaAsignarLista()
    {
        var idCompania = Guid.NewGuid();
        var parametros = new[]
        {
            new ParametroIncentivoFiltro("v1", "p1", "t1", "c1"),
            new ParametroIncentivoFiltro("v2")
        };

        var filtro = new FiltroVentasResumen(
            idCompania,
            new DateTime(2025, 1, 1),
            new DateTime(2025, 12, 31),
            parametros: parametros);

        Assert.NotNull(filtro.Parametros);
        Assert.Equal(2, filtro.Parametros.Count);
        Assert.Equal("v1", filtro.Parametros[0].Valor);
        Assert.Equal("p1", filtro.Parametros[0].Parametro);
        Assert.Equal("v2", filtro.Parametros[1].Valor);
    }
}
