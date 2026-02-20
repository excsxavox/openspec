using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarMetodosPagoCasoDeUso.
/// </summary>
public class ConsultarMetodosPagoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IMetodoPagoRepositorio> _mockRepositorio;
    private readonly ConsultarMetodosPagoCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias
    /// </summary>
    public ConsultarMetodosPagoCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IMetodoPagoRepositorio>();
        _casoDeUso = new ConsultarMetodosPagoCasoDeUso(_mockRepositorio.Object);
    }

    [Fact]
    public async Task EjecutarAsync_ConMetodosPagoExistentes_DeberiaRetornarLista()
    {
        var idVenta = Guid.NewGuid();
        var request = new ConsultarMetodosPagoRequest { IdVentas = idVenta };

        var metodoPago = new MetodoPago
        {
            IdMetodosPago = Guid.NewGuid(),
            IdVentas = idVenta,
            IdCatTipoMetodoPago = "TARJETA_CREDITO",
            InformacionMetodoPago = "{\"NumeroTarjeta\":\"****1234\",\"TitularTarjeta\":\"Juan Perez\",\"FechaExpiracion\":\"12/28\",\"TipoTarjeta\":\"VISA\"}"
        };
        metodoPago.MarcarCreacion("test");

        _mockRepositorio
            .Setup(r => r.ObtenerPorVentaAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPago> { metodoPago });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.True(resultado.Valor!.MetodosPago.Count > 0);
        Assert.Equal(idVenta, resultado.Valor.MetodosPago[0].IdVentas);
        Assert.NotNull(resultado.Valor.MetodosPago[0].TarjetaCredito);
    }

    [Fact]
    public async Task EjecutarAsync_SinMetodosPago_DeberiaRetornarListaVacia()
    {
        var idVenta = Guid.NewGuid();
        var request = new ConsultarMetodosPagoRequest { IdVentas = idVenta };

        _mockRepositorio
            .Setup(r => r.ObtenerPorVentaAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPago>());

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(0, resultado.Valor!.MetodosPago.Count);
    }

    [Fact]
    public async Task EjecutarAsync_ConTransferenciaBancaria_DeberiaDeserializarCorrectamente()
    {
        var idVenta = Guid.NewGuid();
        var request = new ConsultarMetodosPagoRequest { IdVentas = idVenta };

        var metodoPago = new MetodoPago
        {
            IdMetodosPago = Guid.NewGuid(),
            IdVentas = idVenta,
            IdCatTipoMetodoPago = "TRANSFERENCIA_BANCARIA",
            InformacionMetodoPago = "{\"NombreBanco\":\"Banco Pichincha\",\"NumeroCuenta\":\"2200123456\",\"TipoCuenta\":\"AHORRO\"}"
        };
        metodoPago.MarcarCreacion("test");

        _mockRepositorio
            .Setup(r => r.ObtenerPorVentaAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPago> { metodoPago });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.NotNull(resultado.Valor!.MetodosPago[0].TransferenciaBancaria);
        Assert.Equal("Banco Pichincha", resultado.Valor.MetodosPago[0].TransferenciaBancaria!.NombreBanco);
    }

    [Fact]
    public async Task EjecutarAsync_ConJsonInvalido_DeberiaRetornarMetodoPagoSinDeserializar()
    {
        var idVenta = Guid.NewGuid();
        var request = new ConsultarMetodosPagoRequest { IdVentas = idVenta };

        var metodoPago = new MetodoPago
        {
            IdMetodosPago = Guid.NewGuid(),
            IdVentas = idVenta,
            IdCatTipoMetodoPago = "EFECTIVO",
            InformacionMetodoPago = "json-invalido"
        };
        metodoPago.MarcarCreacion("test");

        _mockRepositorio
            .Setup(r => r.ObtenerPorVentaAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPago> { metodoPago });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Null(resultado.Valor!.MetodosPago[0].TarjetaCredito);
        Assert.Null(resultado.Valor.MetodosPago[0].TransferenciaBancaria);
    }

    [Fact]
    public async Task EjecutarAsync_ConInformacionVacia_DeberiaRetornarMetodoPagoSinDeserializar()
    {
        var idVenta = Guid.NewGuid();
        var request = new ConsultarMetodosPagoRequest { IdVentas = idVenta };

        var metodoPago = new MetodoPago
        {
            IdMetodosPago = Guid.NewGuid(),
            IdVentas = idVenta,
            IdCatTipoMetodoPago = "EFECTIVO",
            InformacionMetodoPago = ""
        };
        metodoPago.MarcarCreacion("test");

        _mockRepositorio
            .Setup(r => r.ObtenerPorVentaAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPago> { metodoPago });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Null(resultado.Valor!.MetodosPago[0].TarjetaCredito);
        Assert.Null(resultado.Valor.MetodosPago[0].TransferenciaBancaria);
    }
}
