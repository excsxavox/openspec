using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using Xunit;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarPagosInstalmentosCasoDeUso"/>.
/// </summary>
public class ConsultarPagosInstalmentosCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioPagosInstalmentos> _mockServicioPagos;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarPagosInstalmentosCasoDeUso _casoDeUso;

    public ConsultarPagosInstalmentosCasoDeUsoPruebasUnitarias()
    {
        _mockServicioPagos = new Mock<IServicioPagosInstalmentos>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarPagosInstalmentosCasoDeUso(
            _mockServicioPagos.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConServicioPagosInstalmentosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarPagosInstalmentosCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("servicioPagosInstalmentos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarPagosInstalmentosCasoDeUso(_mockServicioPagos.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConDatosExternos_DeberiaRetornarPagosMapeados()
    {
        var idContrato = 12345L;
        var request = new ConsultarPagosInstalmentosRequest(idContrato);
        var pagosExternos = new PagosInstalmentosExternoDto
        {
            Total = 100m,
            TotalPaid = 50m,
            TotalCreditNote = 0m,
            Installments =
            [
                new InstalmentoExternoDto
                {
                    PaymentInstallmentId = 1,
                    ContractId = (int)idContrato,
                    PaymentInstallmentNumber = 1,
                    DateToPay = "2025-01-15T00:00:00Z",
                    CreatedDate = "2025-01-01T00:00:00Z",
                    DatePaid = null,
                    InstallmentAmount = 50m,
                    InstallmentStatusName = "Pagado"
                }
            ]
        };

        _mockServicioPagos
            .Setup(s => s.ObtenerPagosInstalmentosAsync(
                idContrato.ToString(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagosExternos);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Pagos);
        Assert.Equal(100m, resultado.Pagos.Total);
        Assert.Equal(50m, resultado.Pagos.TotalPaid);
        Assert.Single(resultado.Pagos.Installments);
        Assert.Equal(1, resultado.Pagos.Installments[0].PaymentInstallmentId);
        Assert.Equal(50m, resultado.Pagos.Installments[0].InstallmentAmount);
        Assert.Equal("Pagado", resultado.Pagos.Installments[0].InstallmentStatusName);
    }

    [Fact]
    public async Task EjecutarAsync_ConFechasFormatoDdMmYyyy_DeberiaParsearCorrectamente()
    {
        var request = new ConsultarPagosInstalmentosRequest(1);
        var pagosExternos = new PagosInstalmentosExternoDto
        {
            Total = 0m,
            TotalPaid = 0m,
            TotalCreditNote = 0m,
            Installments =
            [
                new InstalmentoExternoDto
                {
                    PaymentInstallmentId = 1,
                    ContractId = 1,
                    PaymentInstallmentNumber = 1,
                    DateToPay = "15-01-2025",
                    CreatedDate = "01/01/2025",
                    DatePaid = null,
                    InstallmentAmount = 0m,
                    InstallmentStatusName = ""
                }
            ]
        };

        _mockServicioPagos
            .Setup(s => s.ObtenerPagosInstalmentosAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagosExternos);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado.Pagos);
        Assert.Single(resultado.Pagos.Installments);
        Assert.NotNull(resultado.Pagos.Installments[0].DateToPay);
        Assert.NotNull(resultado.Pagos.Installments[0].CreatedDate);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoServicioRetornaNull_DeberiaRetornarResponseConPagosNull()
    {
        var request = new ConsultarPagosInstalmentosRequest(999);
        _mockServicioPagos
            .Setup(s => s.ObtenerPagosInstalmentosAsync(
                "999",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((PagosInstalmentosExternoDto?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Null(resultado.Pagos);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoServicioLanzaExcepcion_DeberiaRetornarResponseConPagosNull()
    {
        var request = new ConsultarPagosInstalmentosRequest(1);
        _mockServicioPagos
            .Setup(s => s.ObtenerPagosInstalmentosAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error API externa"));

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Null(resultado.Pagos);
    }

    [Fact]
    public async Task EjecutarAsync_ConInstalmentoFechaNullOVacia_DeberiaRetornarFechasNull()
    {
        var request = new ConsultarPagosInstalmentosRequest(1);
        var pagosExternos = new PagosInstalmentosExternoDto
        {
            Total = 0m,
            TotalPaid = 0m,
            TotalCreditNote = 0m,
            Installments =
            [
                new InstalmentoExternoDto
                {
                    PaymentInstallmentId = 1,
                    ContractId = 1,
                    PaymentInstallmentNumber = 1,
                    DateToPay = null,
                    CreatedDate = "",
                    DatePaid = "   ",
                    InstallmentAmount = 0m,
                    InstallmentStatusName = ""
                }
            ]
        };

        _mockServicioPagos
            .Setup(s => s.ObtenerPagosInstalmentosAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagosExternos);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado.Pagos);
        Assert.Single(resultado.Pagos.Installments);
        Assert.Null(resultado.Pagos.Installments[0].DateToPay);
        Assert.Null(resultado.Pagos.Installments[0].CreatedDate);
        Assert.Null(resultado.Pagos.Installments[0].DatePaid);
        Assert.Equal(string.Empty, resultado.Pagos.Installments[0].InstallmentStatusName);
    }
}
