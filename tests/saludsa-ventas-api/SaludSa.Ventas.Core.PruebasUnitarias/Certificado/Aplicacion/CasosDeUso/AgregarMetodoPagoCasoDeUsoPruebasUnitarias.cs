using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para AgregarMetodoPagoCasoDeUso.
/// </summary>
public class AgregarMetodoPagoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IMetodoPagoRepositorio> _mockRepositorio;
    private readonly AgregarMetodoPagoCasoDeUso _casoDeUso;

    public AgregarMetodoPagoCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IMetodoPagoRepositorio>();
        _casoDeUso = new AgregarMetodoPagoCasoDeUso(_mockRepositorio.Object);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarResultadoExitoso()
    {
        var idVenta = Guid.NewGuid();
        var request = new AgregarMetodoPagoRequest
        {
            IdVentas = idVenta,
            IdCatTipoMetodoPago = "TARJETA_CREDITO",
            UsuarioCreacion = "usuario-test"
        };

        _mockRepositorio
            .Setup(r => r.AgregarAsync(It.IsAny<MetodoPago>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MetodoPago m, CancellationToken _) => m);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Equal(idVenta, resultado.Valor!.IdVentas);
        Assert.Equal("TARJETA_CREDITO", resultado.Valor.IdCatTipoMetodoPago);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdVentasVacio_DeberiaRetornarFallo()
    {
        var request = new AgregarMetodoPagoRequest
        {
            IdVentas = Guid.Empty,
            IdCatTipoMetodoPago = "TARJETA_CREDITO",
            UsuarioCreacion = "usuario-test"
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("ID de venta", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConTipoMetodoPagoVacio_DeberiaRetornarFallo()
    {
        var request = new AgregarMetodoPagoRequest
        {
            IdVentas = Guid.NewGuid(),
            IdCatTipoMetodoPago = "",
            UsuarioCreacion = "usuario-test"
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("tipo de método de pago", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }
}
