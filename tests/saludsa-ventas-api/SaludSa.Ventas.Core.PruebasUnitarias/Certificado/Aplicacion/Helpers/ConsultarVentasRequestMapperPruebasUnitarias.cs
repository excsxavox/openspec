using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarVentasRequestMapper"/> (ConstruirDesdeParametrosDigitalizacion).
/// </summary>
public class ConsultarVentasRequestMapperPruebasUnitarias
{
    [Fact]
    public void ConstruirDesdeParametrosDigitalizacion_ConParametrosVacios_DeberiaMapearValoresNulos()
    {
        var parametros = new ParametrosConsultaDigitalizacion();

        var resultado = ConsultarVentasRequestMapper.ConstruirDesdeParametrosDigitalizacion(parametros);

        Assert.NotNull(resultado);
        Assert.Null(resultado.IdCatEstado);
        Assert.Null(resultado.IdsCatEstado);
        Assert.Null(resultado.IdGrupoProducto);
        Assert.Null(resultado.IdProducto);
        Assert.Null(resultado.IdPlan);
        Assert.Null(resultado.IdsGrupoProducto);
        Assert.Null(resultado.IdsProducto);
        Assert.Null(resultado.IdsPlan);
        Assert.Null(resultado.IdJerarquiaZona);
        Assert.Null(resultado.IdLugar);
        Assert.Null(resultado.FechaVentaDesde);
        Assert.Null(resultado.FechaVentaHasta);
        Assert.Null(resultado.IdsClientes);
    }

    [Fact]
    public void ConstruirDesdeParametrosDigitalizacion_ConParametrosCompletos_DeberiaMapearTodosLosValores()
    {
        var idZona = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        var fechaDesde = new DateTime(2025, 1, 1);
        var fechaHasta = new DateTime(2025, 12, 31);
        var idsClientes = new List<Guid> { Guid.NewGuid() };
        var idsEstado = new List<string> { "ACT", "ANU" };
        var idsGrupo = new List<int> { 1, 2 };
        var idsProducto = new List<int> { 10 };
        var idsPlan = new List<int> { 100 };

        var parametros = new ParametrosConsultaDigitalizacion(
            IdCatEstado: "ACT",
            IdsCatEstado: idsEstado,
            IdGrupoProducto: 1,
            IdProducto: 10,
            IdPlan: 100,
            IdsGrupoProducto: idsGrupo,
            IdsProducto: idsProducto,
            IdsPlan: idsPlan,
            IdJerarquiaZona: idZona,
            IdLugar: idLugar,
            FechaVentaDesde: fechaDesde,
            FechaVentaHasta: fechaHasta,
            IdsClientes: idsClientes);

        var resultado = ConsultarVentasRequestMapper.ConstruirDesdeParametrosDigitalizacion(parametros);

        Assert.NotNull(resultado);
        Assert.Equal("ACT", resultado.IdCatEstado);
        Assert.Equal(idsEstado, resultado.IdsCatEstado);
        Assert.Equal(1, resultado.IdGrupoProducto);
        Assert.Equal(10, resultado.IdProducto);
        Assert.Equal(100, resultado.IdPlan);
        Assert.Equal(idsGrupo, resultado.IdsGrupoProducto);
        Assert.Equal(idsProducto, resultado.IdsProducto);
        Assert.Equal(idsPlan, resultado.IdsPlan);
        Assert.Equal(idZona, resultado.IdJerarquiaZona);
        Assert.Equal(idLugar, resultado.IdLugar);
        Assert.Equal(fechaDesde, resultado.FechaVentaDesde);
        Assert.Equal(fechaHasta, resultado.FechaVentaHasta);
        Assert.Equal(idsClientes, resultado.IdsClientes);
    }
}
