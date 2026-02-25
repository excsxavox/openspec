using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarVentasRequestMapper"/>.
/// </summary>
public class ConsultarVentasRequestMapperPruebasUnitarias
{
    [Fact]
    public void ConstruirDesdeParametrosDigitalizacion_ConParametrosCompletos_DeberiaMapearTodosLosCampos()
    {
        var idZona = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        var fechaDesde = new DateTime(2024, 1, 1);
        var fechaHasta = new DateTime(2024, 12, 31);
        var idsClientes = new List<Guid> { Guid.NewGuid() };

        var parametros = new ParametrosConsultaDigitalizacion(
            IdCatEstado: "EST-1",
            IdsCatEstado: new[] { "EST-1", "EST-2" },
            IdGrupoProducto: 10,
            IdProducto: 20,
            IdPlan: 30,
            IdsGrupoProducto: new[] { 10, 11 },
            IdsProducto: new[] { 20, 21 },
            IdsPlan: new[] { 30, 31 },
            IdJerarquiaZona: idZona,
            IdLugar: idLugar,
            FechaVentaDesde: fechaDesde,
            FechaVentaHasta: fechaHasta,
            IdsClientes: idsClientes);

        var resultado = ConsultarVentasRequestMapper.ConstruirDesdeParametrosDigitalizacion(parametros);

        Assert.NotNull(resultado);
        Assert.Equal("EST-1", resultado.IdCatEstado);
        Assert.Equal(idZona, resultado.IdJerarquiaZona);
        Assert.Equal(idLugar, resultado.IdLugar);
        Assert.Equal(fechaDesde, resultado.FechaVentaDesde);
        Assert.Equal(fechaHasta, resultado.FechaVentaHasta);
        Assert.Equal(idsClientes, resultado.IdsClientes);
        Assert.NotNull(resultado.IdsCatEstado);
        Assert.Equal(2, resultado.IdsCatEstado!.Count());
        Assert.Equal(10, resultado.IdGrupoProducto);
        Assert.Equal(20, resultado.IdProducto);
        Assert.Equal(30, resultado.IdPlan);
    }

    [Fact]
    public void ConstruirDesdeParametrosDigitalizacion_ConParametrosMinimos_DeberiaRetornarRequestConValoresPorDefecto()
    {
        var parametros = new ParametrosConsultaDigitalizacion();

        var resultado = ConsultarVentasRequestMapper.ConstruirDesdeParametrosDigitalizacion(parametros);

        Assert.NotNull(resultado);
        Assert.Null(resultado.IdCatEstado);
        Assert.Null(resultado.IdJerarquiaZona);
        Assert.Null(resultado.IdLugar);
        Assert.Null(resultado.FechaVentaDesde);
        Assert.Null(resultado.FechaVentaHasta);
        Assert.Null(resultado.IdsClientes);
    }
}
