using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarVentasRequestMapper"/> (ConstruirDesdeParametrosDigitalizacion).
/// </summary>
public class ConsultarVentasRequestMapperPruebasUnitarias
{
    [Fact]
    public void ConstruirDesdeParametrosDigitalizacion_ConParametrosVacios_DeberiaRetornarRequestConNoForzarEstadoCompletadoTrue()
    {
        var parametros = new ParametrosConsultaDigitalizacion();

        var request = ConsultarVentasRequestMapper.ConstruirDesdeParametrosDigitalizacion(parametros);

        Assert.True(request.NoForzarEstadoCompletadoPorDefecto);
        Assert.Null(request.IdCatEstado);
        Assert.Null(request.EstadosAffinity);
        Assert.Null(request.SoloVentasConDocumentoConNumeroCertificado);
        Assert.Null(request.IdsClientes);
    }

    [Fact]
    public void ConstruirDesdeParametrosDigitalizacion_ConEstadosAffinity_DeberiaMapearAlRequest()
    {
        var estados = new[] { "Vigente", "Anulado" };
        var parametros = new ParametrosConsultaDigitalizacion(EstadosAffinity: estados);

        var request = ConsultarVentasRequestMapper.ConstruirDesdeParametrosDigitalizacion(parametros);

        Assert.True(request.NoForzarEstadoCompletadoPorDefecto);
        Assert.NotNull(request.EstadosAffinity);
        Assert.Equal(estados, request.EstadosAffinity);
    }

    [Fact]
    public void ConstruirDesdeParametrosDigitalizacion_ConSoloVentasConDocumentoConNumeroCertificado_DeberiaMapearAlRequest()
    {
        var parametros = new ParametrosConsultaDigitalizacion(SoloVentasConDocumentoConNumeroCertificado: true);

        var request = ConsultarVentasRequestMapper.ConstruirDesdeParametrosDigitalizacion(parametros);

        Assert.True(request.NoForzarEstadoCompletadoPorDefecto);
        Assert.True(request.SoloVentasConDocumentoConNumeroCertificado);
    }

    [Fact]
    public void ConstruirDesdeParametrosDigitalizacion_ConIdsClientes_DeberiaMapearAlRequest()
    {
        var idsClientes = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };
        var parametros = new ParametrosConsultaDigitalizacion(IdsClientes: idsClientes);

        var request = ConsultarVentasRequestMapper.ConstruirDesdeParametrosDigitalizacion(parametros);

        Assert.True(request.NoForzarEstadoCompletadoPorDefecto);
        Assert.NotNull(request.IdsClientes);
        Assert.Equal(idsClientes, request.IdsClientes);
    }

    [Fact]
    public void ConstruirDesdeParametrosDigitalizacion_ConFechasYIdsPlan_DeberiaMapearAlRequest()
    {
        var desde = new DateTime(2025, 1, 1);
        var hasta = new DateTime(2025, 12, 31);
        var parametros = new ParametrosConsultaDigitalizacion(
            FechaVentaDesde: desde,
            FechaVentaHasta: hasta,
            IdsPlan: new[] { 1, 2, 3 });

        var request = ConsultarVentasRequestMapper.ConstruirDesdeParametrosDigitalizacion(parametros);

        Assert.True(request.NoForzarEstadoCompletadoPorDefecto);
        Assert.Equal(desde, request.FechaVentaDesde);
        Assert.Equal(hasta, request.FechaVentaHasta);
        Assert.NotNull(request.IdsPlan);
        Assert.Equal(new[] { 1, 2, 3 }, request.IdsPlan);
    }
}
