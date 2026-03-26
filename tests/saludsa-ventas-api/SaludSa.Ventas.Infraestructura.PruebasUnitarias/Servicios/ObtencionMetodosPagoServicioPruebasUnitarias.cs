using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ObtencionMetodosPagoServicio"/>
/// </summary>
public class ObtencionMetodosPagoServicioPruebasUnitarias
{
    private readonly Mock<IVentaRepositorio> _mockVentaRepositorio;
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<IDocumentoRepositorio> _mockDocumentoRepositorio;
    private readonly Mock<IMetodoPagoClienteRepositorio> _mockMetodoPagoClienteRepositorio;
    private readonly Mock<IContactoRepositorio> _mockContactoRepositorio;
    private readonly Mock<IInmuebleRepositorio> _mockInmuebleRepositorio;
    private readonly Mock<ISeguridadGrpcClient> _mockSeguridadGrpcClient;
    private readonly Mock<ICatalogosGrpcClient> _mockCatalogosGrpcClient;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly DependenciasRepositoriosVenta _repositorios;

    public ObtencionMetodosPagoServicioPruebasUnitarias()
    {
        _mockVentaRepositorio = new Mock<IVentaRepositorio>();
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockDocumentoRepositorio = new Mock<IDocumentoRepositorio>();
        _mockMetodoPagoClienteRepositorio = new Mock<IMetodoPagoClienteRepositorio>();
        _mockContactoRepositorio = new Mock<IContactoRepositorio>();
        _mockInmuebleRepositorio = new Mock<IInmuebleRepositorio>();
        _mockSeguridadGrpcClient = new Mock<ISeguridadGrpcClient>();
        _mockCatalogosGrpcClient = new Mock<ICatalogosGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();

        _repositorios = new DependenciasRepositoriosVenta(
            _mockVentaRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockDocumentoRepositorio.Object,
            _mockMetodoPagoClienteRepositorio.Object,
            _mockContactoRepositorio.Object,
            _mockInmuebleRepositorio.Object);
    }

    private ObtencionMetodosPagoServicio CrearServicio()
    {
        return new ObtencionMetodosPagoServicio(
            _repositorios,
            _mockSeguridadGrpcClient.Object,
            _mockCatalogosGrpcClient.Object,
            _mockLogger.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConRepositoriosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionMetodosPagoServicio(null!, _mockSeguridadGrpcClient.Object, _mockCatalogosGrpcClient.Object, _mockLogger.Object));

        Assert.Equal("repositorios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConSeguridadGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionMetodosPagoServicio(_repositorios, null!, _mockCatalogosGrpcClient.Object, _mockLogger.Object));

        Assert.Equal("seguridadGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCatalogosGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionMetodosPagoServicio(_repositorios, _mockSeguridadGrpcClient.Object, null!, _mockLogger.Object));

        Assert.Equal("catalogosGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionMetodosPagoServicio(_repositorios, _mockSeguridadGrpcClient.Object, _mockCatalogosGrpcClient.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region ObtenerMetodosPagoAsync

    [Fact]
    public async Task ObtenerMetodosPagoAsync_ConIdMetodosPagoNulo_DeberiaObtenerDelCliente()
    {
        var idCliente = Guid.NewGuid();
        var venta = CrearVenta(idMetodosPago: null, idClienteTipoContratante: idCliente);
        var metodosPagoEsperados = new List<MetodoPagoCliente>
        {
            CrearMetodoPagoCliente(idCliente)
        };

        _mockMetodoPagoClienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.Is<ConsultarMetodosPagoClienteFiltros>(f => f.IdClientes == idCliente && f.Activo == true),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(metodosPagoEsperados);

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerMetodosPagoAsync(venta);

        Assert.Single(resultado);
        Assert.Equal(idCliente, resultado[0].IdClientes);
    }

    [Fact]
    public async Task ObtenerMetodosPagoAsync_ConIdMetodosPagoVacio_DeberiaObtenerDelCliente()
    {
        var idCliente = Guid.NewGuid();
        var venta = CrearVenta(idMetodosPago: "   ", idClienteTipoContratante: idCliente);
        var metodosPagoEsperados = new List<MetodoPagoCliente>
        {
            CrearMetodoPagoCliente(idCliente)
        };

        _mockMetodoPagoClienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.Is<ConsultarMetodosPagoClienteFiltros>(f => f.IdClientes == idCliente),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(metodosPagoEsperados);

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerMetodosPagoAsync(venta);

        Assert.Single(resultado);
    }

    [Fact]
    public async Task ObtenerMetodosPagoAsync_ConIdMetodosPagoValidos_DeberiaRetornarMetodosEncontrados()
    {
        var idCliente = Guid.NewGuid();
        var idMetodoPago = Guid.NewGuid();
        var venta = CrearVenta(
            idMetodosPago: $"[\"{idMetodoPago}\"]",
            idClienteTipoContratante: idCliente);

        var metodoPago = CrearMetodoPagoCliente(idCliente, idMetodoPago);

        _mockMetodoPagoClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idMetodoPago, It.IsAny<CancellationToken>()))
            .ReturnsAsync(metodoPago);

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerMetodosPagoAsync(venta);

        Assert.Single(resultado);
        Assert.Equal(idMetodoPago, resultado[0].IdMetodosPago);
    }

    [Fact]
    public async Task ObtenerMetodosPagoAsync_ConJsonInvalido_DeberiaObtenerDelCliente()
    {
        var idCliente = Guid.NewGuid();
        var venta = CrearVenta(idMetodosPago: "json-invalido", idClienteTipoContratante: idCliente);
        var metodosPagoEsperados = new List<MetodoPagoCliente>
        {
            CrearMetodoPagoCliente(idCliente)
        };

        _mockMetodoPagoClienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.Is<ConsultarMetodosPagoClienteFiltros>(f => f.IdClientes == idCliente),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(metodosPagoEsperados);

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerMetodosPagoAsync(venta);

        Assert.Single(resultado);
    }

    [Fact]
    public async Task ObtenerMetodosPagoAsync_SinMetodosContratante_DeberiaIncluirMetodosDelTitular()
    {
        var idContratante = Guid.NewGuid();
        var idTitular = Guid.NewGuid();
        var venta = CrearVenta(
            idMetodosPago: null,
            idClienteTipoContratante: idContratante,
            idClienteTipoTitular: idTitular);

        _mockMetodoPagoClienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.Is<ConsultarMetodosPagoClienteFiltros>(f => f.IdClientes == idContratante && f.Activo == true),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPagoCliente>());

        var metodosTitular = new List<MetodoPagoCliente> { CrearMetodoPagoCliente(idTitular) };

        _mockMetodoPagoClienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.Is<ConsultarMetodosPagoClienteFiltros>(f => f.IdClientes == idTitular && f.Activo == true),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(metodosTitular);

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerMetodosPagoAsync(venta);

        Assert.Single(resultado);
        Assert.Equal(idTitular, resultado[0].IdClientes);
    }

    [Fact]
    public async Task ObtenerMetodosPagoAsync_ConContratanteYTitularDistintos_DeberiaUnificarYOrdenarPorFechaCreacion()
    {
        var idContratante = Guid.NewGuid();
        var idTitular = Guid.NewGuid();
        var venta = CrearVenta(
            idMetodosPago: null,
            idClienteTipoContratante: idContratante,
            idClienteTipoTitular: idTitular);

        var metodoContratante = CrearMetodoPagoCliente(idContratante);
        metodoContratante.FechaCreacion = DateTime.UtcNow.AddDays(-1);
        var metodoTitular = CrearMetodoPagoCliente(idTitular);
        metodoTitular.FechaCreacion = DateTime.UtcNow.AddDays(-2);

        _mockMetodoPagoClienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.Is<ConsultarMetodosPagoClienteFiltros>(f => f.IdClientes == idContratante && f.Activo == true),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPagoCliente> { metodoContratante });

        _mockMetodoPagoClienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.Is<ConsultarMetodosPagoClienteFiltros>(f => f.IdClientes == idTitular && f.Activo == true),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPagoCliente> { metodoTitular });

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerMetodosPagoAsync(venta);

        Assert.Equal(2, resultado.Count);
        Assert.Equal(metodoContratante.IdMetodosPago, resultado[0].IdMetodosPago);
        Assert.Equal(metodoTitular.IdMetodosPago, resultado[1].IdMetodosPago);
    }

    #endregion

    #region ExtraerDatosMetodoPagoAsync

    [Fact]
    public async Task ExtraerDatosMetodoPagoAsync_ConMetodoPagoNull_DeberiaRetornarValoresPorDefecto()
    {
        var servicio = CrearServicio();
        var (idTipoPago, tipoCuenta, numeroCuenta, idAffinity) =
            await servicio.ExtraerDatosMetodoPagoAsync(null);

        Assert.Equal(1, idTipoPago);
        Assert.Null(tipoCuenta);
        Assert.Null(numeroCuenta);
        Assert.Null(idAffinity);
    }

    [Fact]
    public async Task ExtraerDatosMetodoPagoAsync_ConInformacionVacia_DeberiaRetornarValoresPorDefecto()
    {
        var metodoPago = new MetodoPagoCliente { InformacionMetodoPago = "  " };
        var servicio = CrearServicio();

        var (idTipoPago, tipoCuenta, numeroCuenta, idAffinity) =
            await servicio.ExtraerDatosMetodoPagoAsync(metodoPago);

        Assert.Equal(1, idTipoPago);
        Assert.Null(tipoCuenta);
        Assert.Null(numeroCuenta);
        Assert.Null(idAffinity);
    }

    [Fact]
    public async Task ExtraerDatosMetodoPagoAsync_ConTarjetaCredito_DeberiaExtraerDatos()
    {
        var json = "{\"idTipoPago\":3,\"NumeroTarjeta\":\"1234567890\",\"TipoTarjeta\":\"VISA\",\"IdAffinity\":\"5\"}";
        var metodoPago = new MetodoPagoCliente { InformacionMetodoPago = json };
        var servicio = CrearServicio();

        var (idTipoPago, tipoCuenta, numeroCuenta, idAffinity) =
            await servicio.ExtraerDatosMetodoPagoAsync(metodoPago);

        Assert.Equal(3, idTipoPago);
        Assert.Equal("VISA", tipoCuenta);
        Assert.Equal("1234567890", numeroCuenta);
        Assert.Equal(5, idAffinity);
    }

    [Fact]
    public async Task ExtraerDatosMetodoPagoAsync_ConCuentaBancaria_DeberiaExtraerDatos()
    {
        var json = "{\"idTipoPago\":2,\"NumeroCuenta\":\"9876543210\",\"TipoCuenta\":\"AHORROS\"}";
        var metodoPago = new MetodoPagoCliente { InformacionMetodoPago = json };
        var servicio = CrearServicio();

        var (idTipoPago, tipoCuenta, numeroCuenta, _) =
            await servicio.ExtraerDatosMetodoPagoAsync(metodoPago);

        Assert.Equal(2, idTipoPago);
        Assert.Equal("AHORROS", tipoCuenta);
        Assert.Equal("9876543210", numeroCuenta);
    }

    [Fact]
    public async Task ExtraerDatosMetodoPagoAsync_ConJsonConPayload_DeberiaExtraerDesdePayload()
    {
        var json = "{\"payload\":{\"idTipoPago\":4,\"NumeroTarjeta\":\"5555\",\"TipoTarjeta\":\"MC\",\"IdAffinity\":7}}";
        var metodoPago = new MetodoPagoCliente { InformacionMetodoPago = json };
        var servicio = CrearServicio();

        var (idTipoPago, tipoCuenta, numeroCuenta, idAffinity) =
            await servicio.ExtraerDatosMetodoPagoAsync(metodoPago);

        Assert.Equal(4, idTipoPago);
        Assert.Equal("MC", tipoCuenta);
        Assert.Equal("5555", numeroCuenta);
        Assert.Equal(7, idAffinity);
    }

    [Fact]
    public async Task ExtraerDatosMetodoPagoAsync_ConJsonInvalido_DeberiaRetornarValoresPorDefecto()
    {
        var metodoPago = new MetodoPagoCliente { InformacionMetodoPago = "esto-no-es-json" };
        var servicio = CrearServicio();

        var (idTipoPago, tipoCuenta, numeroCuenta, idAffinity) =
            await servicio.ExtraerDatosMetodoPagoAsync(metodoPago);

        Assert.Equal(1, idTipoPago);
        Assert.Null(tipoCuenta);
        Assert.Null(numeroCuenta);
        Assert.Null(idAffinity);
    }

    [Fact]
    public async Task ExtraerDatosMetodoPagoAsync_ConCuentaEncriptada_DeberiaDesencriptar()
    {
        var cuentaEncriptada = new string('A', 120) + "/+=";
        var cuentaDesencriptada = "1234567890";
        var json = $"{{\"NumeroCuenta\":\"{cuentaEncriptada}\",\"TipoCuenta\":\"CORRIENTE\"}}";
        var metodoPago = new MetodoPagoCliente { InformacionMetodoPago = json };

        _mockSeguridadGrpcClient
            .Setup(s => s.DesencriptarRSAAsync(cuentaEncriptada, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cuentaDesencriptada);

        var servicio = CrearServicio();
        var (_, _, numeroCuenta, _) = await servicio.ExtraerDatosMetodoPagoAsync(metodoPago);

        Assert.Equal(cuentaDesencriptada, numeroCuenta);
    }

    [Fact]
    public async Task ExtraerDatosMetodoPagoAsync_ConCuentaNoEncriptada_DeberiaUsarDirectamente()
    {
        var cuentaClara = "1234567890";
        var json = $"{{\"NumeroCuenta\":\"{cuentaClara}\",\"TipoCuenta\":\"AHORROS\"}}";
        var metodoPago = new MetodoPagoCliente { InformacionMetodoPago = json };
        var servicio = CrearServicio();

        var (_, _, numeroCuenta, _) = await servicio.ExtraerDatosMetodoPagoAsync(metodoPago);

        Assert.Equal(cuentaClara, numeroCuenta);
        _mockSeguridadGrpcClient.Verify(
            s => s.DesencriptarRSAAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExtraerDatosMetodoPagoAsync_ConErrorAlDesencriptar_DeberiaUsarValorEncriptado()
    {
        var cuentaEncriptada = new string('A', 120) + "/+=";
        var json = $"{{\"NumeroCuenta\":\"{cuentaEncriptada}\",\"TipoCuenta\":\"CORRIENTE\"}}";
        var metodoPago = new MetodoPagoCliente { InformacionMetodoPago = json };

        _mockSeguridadGrpcClient
            .Setup(s => s.DesencriptarRSAAsync(cuentaEncriptada, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error de desencriptación"));

        var servicio = CrearServicio();
        var (_, _, numeroCuenta, _) = await servicio.ExtraerDatosMetodoPagoAsync(metodoPago);

        Assert.Equal(cuentaEncriptada, numeroCuenta);
        _mockLogger.Verify(
            l => l.Warning(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ExtraerDatosMetodoPagoAsync_ConIdAffinityNumerico_DeberiaExtraerCorrectamente()
    {
        var json = "{\"IdAffinity\":10,\"NumeroCuenta\":\"111\"}";
        var metodoPago = new MetodoPagoCliente { InformacionMetodoPago = json };
        var servicio = CrearServicio();

        var (_, _, _, idAffinity) = await servicio.ExtraerDatosMetodoPagoAsync(metodoPago);

        Assert.Equal(10, idAffinity);
    }

    #endregion

    #region Helpers

    private static Venta CrearVenta(
        string? idMetodosPago = null,
        Guid? idClienteTipoContratante = null,
        Guid? idClienteTipoTitular = null)
    {
        var contratante = idClienteTipoContratante ?? Guid.NewGuid();
        return new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdMetodosPago = idMetodosPago,
            IdClienteTipoContratante = contratante,
            IdClienteTipoTitular = idClienteTipoTitular ?? contratante,
            IdCompania = Guid.NewGuid(),
            IdGrupoProducto = 1,
            IdProducto = 1,
            IdPlan = 100,
            Monto = 50m
        };
    }

    private static MetodoPagoCliente CrearMetodoPagoCliente(Guid idCliente, Guid? idMetodoPago = null)
    {
        return new MetodoPagoCliente
        {
            IdMetodosPago = idMetodoPago ?? Guid.NewGuid(),
            IdClientes = idCliente,
            Activo = true,
            InformacionMetodoPago = "{\"idTipoPago\":1}"
        };
    }

    #endregion
}
