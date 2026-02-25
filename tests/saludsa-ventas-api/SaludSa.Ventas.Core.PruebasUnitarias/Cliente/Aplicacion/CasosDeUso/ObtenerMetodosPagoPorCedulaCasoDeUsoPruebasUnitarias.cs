using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Entidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ObtenerMetodosPagoPorCedulaCasoDeUso.
/// </summary>
public class ObtenerMetodosPagoPorCedulaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IMetodoPagoClienteRepositorio> _mockMetodoPagoRepositorio;
    private readonly Mock<ISeguridadGrpcClient> _mockSeguridadGrpcClient;
    private readonly Mock<ILogger<ObtenerMetodosPagoPorCedulaCasoDeUso>> _mockLogger;
    private readonly ObtenerMetodosPagoPorCedulaCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias para ObtenerMetodosPagoPorCedulaCasoDeUso.
    /// </summary>
    public ObtenerMetodosPagoPorCedulaCasoDeUsoPruebasUnitarias()
    {
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockMetodoPagoRepositorio = new Mock<IMetodoPagoClienteRepositorio>();
        _mockSeguridadGrpcClient = new Mock<ISeguridadGrpcClient>();
        _mockLogger = new Mock<ILogger<ObtenerMetodosPagoPorCedulaCasoDeUso>>();
        _casoDeUso = new ObtenerMetodosPagoPorCedulaCasoDeUso(
            _mockIntervinienteRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockMetodoPagoRepositorio.Object,
            _mockSeguridadGrpcClient.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConIntervinienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerMetodosPagoPorCedulaCasoDeUso(
                null!,
                _mockClienteRepositorio.Object,
                _mockMetodoPagoRepositorio.Object,
                _mockSeguridadGrpcClient.Object,
                _mockLogger.Object));
        Assert.Equal("intervinienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerMetodosPagoPorCedulaCasoDeUso(
                _mockIntervinienteRepositorio.Object,
                null!,
                _mockMetodoPagoRepositorio.Object,
                _mockSeguridadGrpcClient.Object,
                _mockLogger.Object));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConMetodoPagoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerMetodosPagoPorCedulaCasoDeUso(
                _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object,
                null!,
                _mockSeguridadGrpcClient.Object,
                _mockLogger.Object));
        Assert.Equal("metodoPagoClienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConSeguridadGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerMetodosPagoPorCedulaCasoDeUso(
                _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockMetodoPagoRepositorio.Object,
                null!,
                _mockLogger.Object));
        Assert.Equal("seguridadGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerMetodosPagoPorCedulaCasoDeUso(
                _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockMetodoPagoRepositorio.Object,
                _mockSeguridadGrpcClient.Object,
                null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConRequestNull_DeberiaRetornarFallo()
    {
        var resultado = await _casoDeUso.EjecutarAsync(null!);

        Assert.True(resultado.EsFallido);
        Assert.Contains("solicitud es requerida", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdentificacionVacia_DeberiaRetornarFallo()
    {
        var request = new ObtenerMetodosPagoPorCedulaRequest("", Guid.NewGuid());
        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("número de identificación es requerido", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaVacio_DeberiaRetornarFallo()
    {
        var request = new ObtenerMetodosPagoPorCedulaRequest("1234567890", Guid.Empty);
        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("ID de compañía es requerido", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConIntervinienteNoExistente_DeberiaRetornarFallo()
    {
        var idCompania = Guid.NewGuid();
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionYCompaniaIncluyendoInactivosAsync(
                It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Interviniente?)null);

        var request = new ObtenerMetodosPagoPorCedulaRequest("1234567890", idCompania);
        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró un interviniente activo", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConIntervinienteInactivo_DeberiaRetornarFallo()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = new Interviniente(
            new DatosInterviniente(
                IdCompania: idCompania,
                IdCatTipoIdentificacion: "CEDULA",
                NumeroIdentificacion: "1234567890",
                Nombres: "Juan",
                Apellidos: "Perez",
                IdCatProvincia: "PICHINCHA",
                IdCatCiudad: "QUITO",
                Direccion: "Av. Test"),
            "test");
        interviniente.Eliminar("test");

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionYCompaniaIncluyendoInactivosAsync(
                "1234567890", idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        var request = new ObtenerMetodosPagoPorCedulaRequest("1234567890", idCompania);
        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró un interviniente activo", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConClienteNoExistente_DeberiaRetornarFallo()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = new Interviniente(
            new DatosInterviniente(
                IdCompania: idCompania,
                IdCatTipoIdentificacion: "CEDULA",
                NumeroIdentificacion: "1234567890",
                Nombres: "Juan",
                Apellidos: "Perez",
                IdCatProvincia: "PICHINCHA",
                IdCatCiudad: "QUITO",
                Direccion: "Av. Test"),
            "test");

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionYCompaniaIncluyendoInactivosAsync(
                "1234567890", idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        _mockClienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarClientesFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Entidades.Cliente>());

        var request = new ObtenerMetodosPagoPorCedulaRequest("1234567890", idCompania);
        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró un cliente activo", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConDatosValidos_DeberiaRetornarExito()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = new Interviniente(
            new DatosInterviniente(
                IdCompania: idCompania,
                IdCatTipoIdentificacion: "CEDULA",
                NumeroIdentificacion: "1234567890",
                Nombres: "Juan",
                Apellidos: "Perez",
                IdCatProvincia: "PICHINCHA",
                IdCatCiudad: "QUITO",
                Direccion: "Av. Test"),
            "test");

        var cliente = new Entidades.Cliente(
            interviniente.IdIntervinientes,
            new Entidades.Cliente.ClienteConfiguracion { IdCatGenero = "MASCULINO" },
            "test");

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionYCompaniaIncluyendoInactivosAsync(
                "1234567890", idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        _mockClienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarClientesFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Entidades.Cliente> { cliente });

        _mockMetodoPagoRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarMetodosPagoClienteFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPagoCliente>());

        var request = new ObtenerMetodosPagoPorCedulaRequest("1234567890", idCompania);
        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Empty(resultado.Valor.MetodosPago);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaRetornarFallo()
    {
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionYCompaniaIncluyendoInactivosAsync(
                It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var request = new ObtenerMetodosPagoPorCedulaRequest("1234567890", Guid.NewGuid());
        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al obtener métodos de pago", resultado.Error);
    }
}
