using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para AgregarMetodoPagoClienteCasoDeUso.
/// </summary>
public class AgregarMetodoPagoClienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IMetodoPagoClienteRepositorio> _mockRepositorio;
    private readonly Mock<ISeguridadGrpcClient> _mockSeguridadGrpcClient;
    private readonly AgregarMetodoPagoClienteCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias para AgregarMetodoPagoClienteCasoDeUso.
    /// </summary>
    public AgregarMetodoPagoClienteCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IMetodoPagoClienteRepositorio>();
        _mockSeguridadGrpcClient = new Mock<ISeguridadGrpcClient>();
        _casoDeUso = new AgregarMetodoPagoClienteCasoDeUso(
            _mockRepositorio.Object,
            _mockSeguridadGrpcClient.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AgregarMetodoPagoClienteCasoDeUso(null!, _mockSeguridadGrpcClient.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConSeguridadGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AgregarMetodoPagoClienteCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("seguridadGrpcClient", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConRequestSinTipoMetodoPago_DeberiaRetornarFallo()
    {
        var request = new AgregarMetodoPagoClienteRequest
        {
            IdClientes = Guid.NewGuid(),
            IdCatTipoMetodoPago = "",
            UsuarioCreacion = "test"
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
    }

    [Fact]
    public async Task EjecutarAsync_ConTransferenciaBancariaValida_DeberiaRetornarExito()
    {
        var idCliente = Guid.NewGuid();
        var request = new AgregarMetodoPagoClienteRequest
        {
            IdClientes = idCliente,
            IdCatTipoMetodoPago = "TRANSFERENCIA_BANCARIA",
            UsuarioCreacion = "test",
            TransferenciaBancaria = new TransferenciaBancariaRequest
            {
                NombreBanco = "Banco Test",
                NumeroCuenta = "1234567890",
                TipoCuenta = "AHORRO"
            }
        };

        _mockRepositorio
            .Setup(r => r.AgregarAsync(It.IsAny<MetodoPagoCliente>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MetodoPagoCliente mp, CancellationToken _) => mp);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.NotEqual(Guid.Empty, resultado.Valor.IdMetodosPago);
    }
}
