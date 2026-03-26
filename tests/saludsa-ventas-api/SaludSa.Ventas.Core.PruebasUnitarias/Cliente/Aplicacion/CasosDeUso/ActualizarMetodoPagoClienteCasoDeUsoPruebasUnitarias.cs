using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ActualizarMetodoPagoClienteCasoDeUso.
/// </summary>
public class ActualizarMetodoPagoClienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IMetodoPagoClienteRepositorio> _mockRepositorio;
    private readonly Mock<ISeguridadGrpcClient> _mockSeguridadGrpcClient;
    private readonly Mock<ILogger<ActualizarMetodoPagoClienteCasoDeUso>> _mockLogger;
    private readonly ActualizarMetodoPagoClienteCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias para ActualizarMetodoPagoClienteCasoDeUso.
    /// </summary>
    public ActualizarMetodoPagoClienteCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IMetodoPagoClienteRepositorio>();
        _mockSeguridadGrpcClient = new Mock<ISeguridadGrpcClient>();
        _mockLogger = new Mock<ILogger<ActualizarMetodoPagoClienteCasoDeUso>>();
        _casoDeUso = new ActualizarMetodoPagoClienteCasoDeUso(
            _mockRepositorio.Object,
            _mockSeguridadGrpcClient.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarMetodoPagoClienteCasoDeUso(null!, _mockSeguridadGrpcClient.Object, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConSeguridadGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarMetodoPagoClienteCasoDeUso(_mockRepositorio.Object, null!, _mockLogger.Object));
        Assert.Equal("seguridadGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarMetodoPagoClienteCasoDeUso(_mockRepositorio.Object, _mockSeguridadGrpcClient.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConRequestSinTipoMetodoPago_DeberiaRetornarFallo()
    {
        var request = new ActualizarMetodoPagoClienteRequest
        {
            IdMetodosPago = Guid.NewGuid(),
            IdClientes = Guid.NewGuid(),
            IdCatTipoMetodoPago = ""
        };

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
    }

    [Fact]
    public async Task EjecutarAsync_ConMetodoPagoNoExistente_DeberiaRetornarFallo()
    {
        var idMetodoPago = Guid.NewGuid();
        var request = new ActualizarMetodoPagoClienteRequest
        {
            IdMetodosPago = idMetodoPago,
            IdClientes = Guid.NewGuid(),
            IdCatTipoMetodoPago = "TRANSFERENCIA_BANCARIA",
            TransferenciaBancaria = new Shared.Aplicacion.MetodosPago.TransferenciaBancariaRequest
            {
                NombreBanco = "Banco Test",
                NumeroCuenta = "1234567890",
                TipoCuenta = "AHORRO"
            }
        };

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idMetodoPago, It.IsAny<CancellationToken>()))
            .ReturnsAsync((MetodoPagoCliente?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró el método de pago", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConMetodoPagoInactivo_DeberiaRetornarFallo()
    {
        var idMetodoPago = Guid.NewGuid();
        var request = new ActualizarMetodoPagoClienteRequest
        {
            IdMetodosPago = idMetodoPago,
            IdClientes = Guid.NewGuid(),
            IdCatTipoMetodoPago = "TRANSFERENCIA_BANCARIA",
            TransferenciaBancaria = new Shared.Aplicacion.MetodosPago.TransferenciaBancariaRequest
            {
                NombreBanco = "Banco Test",
                NumeroCuenta = "1234567890",
                TipoCuenta = "AHORRO"
            }
        };

        var metodoPagoInactivo = new MetodoPagoCliente
        {
            IdMetodosPago = idMetodoPago,
            IdClientes = request.IdClientes,
            IdCatTipoMetodoPago = "TRANSFERENCIA_BANCARIA",
            InformacionMetodoPago = "{}",
            Activo = false,
            FechaCreacion = DateTime.UtcNow,
            UsuarioCreacion = "test"
        };

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idMetodoPago, It.IsAny<CancellationToken>()))
            .ReturnsAsync(metodoPagoInactivo);

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("inactivo", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaRetornarFallo()
    {
        var idMetodoPago = Guid.NewGuid();
        var request = new ActualizarMetodoPagoClienteRequest
        {
            IdMetodosPago = idMetodoPago,
            IdClientes = Guid.NewGuid(),
            IdCatTipoMetodoPago = "TRANSFERENCIA_BANCARIA",
            TransferenciaBancaria = new Shared.Aplicacion.MetodosPago.TransferenciaBancariaRequest
            {
                NombreBanco = "Banco Test",
                NumeroCuenta = "1234567890",
                TipoCuenta = "AHORRO"
            }
        };

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idMetodoPago, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al actualizar método de pago", resultado.Error);
    }
}
