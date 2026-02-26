using System.Reflection;
using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Entidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.Clientes.CasosDeUso;

/// <summary>
/// Pruebas unitarias para BuscarClientePorContratanteTitularCasoDeUso.
/// </summary>
public class BuscarClientePorContratanteTitularCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly BuscarClientePorContratanteTitularCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias para BuscarClientePorContratanteTitularCasoDeUso.
    /// </summary>
    public BuscarClientePorContratanteTitularCasoDeUsoPruebasUnitarias()
    {
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new BuscarClientePorContratanteTitularCasoDeUso(
            _mockClienteRepositorio.Object,
            _mockLogger.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BuscarClientePorContratanteTitularCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BuscarClientePorContratanteTitularCasoDeUso(_mockClienteRepositorio.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region Validación

    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaVacio_DeberiaLoguearYLanzarErrorOperacionExceptionConInnerValidacionDominio()
    {
        var excepcion = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(Guid.Empty, "test", 1, 10));

        Assert.Contains("Error al buscar clientes por contratante/titular", excepcion.Message);
        var inner = Assert.IsType<ValidacionDominioException>(excepcion.InnerException);
        Assert.Equal("El IdCompania no puede ser vacío", inner.Message);

        _mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>()),
            Times.Once);
    }

    #endregion

    #region EjecutarAsync - Con Paginación

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var idCompania = Guid.NewGuid();
        var cliente = CrearClienteConIntervinienteNatural(idCompania, "Juan", "Perez", "1234567890");

        _mockClienteRepositorio
            .Setup(r => r.ConsultarConIntervinienteAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                1, 10,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Entidades.Cliente> { cliente }, 1));

        var resultado = await _casoDeUso.EjecutarAsync(idCompania, "Juan", 1, 10);

        Assert.NotNull(resultado);
        Assert.True(resultado.EsPaginada);
        Assert.Single(resultado.Datos);
        Assert.Equal(1, resultado.TotalRegistros);
        Assert.Equal("Juan Perez", resultado.Datos[0].NombreCompleto);
        Assert.Equal("1234567890", resultado.Datos[0].NumeroIdentificacion);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacionYListaVacia_DeberiaRetornarListaVacia()
    {
        var idCompania = Guid.NewGuid();

        _mockClienteRepositorio
            .Setup(r => r.ConsultarConIntervinienteAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Entidades.Cliente>(), 0));

        var resultado = await _casoDeUso.EjecutarAsync(idCompania, "test", 1, 10);

        Assert.NotNull(resultado);
        Assert.True(resultado.EsPaginada);
        Assert.Empty(resultado.Datos);
        Assert.Equal(0, resultado.TotalRegistros);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaLlamarConsultarConIntervinienteAsync()
    {
        var idCompania = Guid.NewGuid();

        _mockClienteRepositorio
            .Setup(r => r.ConsultarConIntervinienteAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Entidades.Cliente>(), 0));

        await _casoDeUso.EjecutarAsync(idCompania, "test", 1, 10);

        _mockClienteRepositorio.Verify(
            r => r.ConsultarConIntervinienteAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                1, 10,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region EjecutarAsync - Sin Paginación

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarRespuestaSinPaginacion()
    {
        var idCompania = Guid.NewGuid();
        var cliente = CrearClienteConIntervinienteNatural(idCompania, "Maria", "Gomez", "0987654321");

        _mockClienteRepositorio
            .Setup(r => r.ConsultarTodosConIntervinienteAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Entidades.Cliente> { cliente });

        var resultado = await _casoDeUso.EjecutarAsync(idCompania, "Maria");

        Assert.NotNull(resultado);
        Assert.False(resultado.EsPaginada);
        Assert.Single(resultado.Datos);
        Assert.Equal("Maria Gomez", resultado.Datos[0].NombreCompleto);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaLlamarConsultarTodosConIntervinienteAsync()
    {
        var idCompania = Guid.NewGuid();

        _mockClienteRepositorio
            .Setup(r => r.ConsultarTodosConIntervinienteAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Entidades.Cliente>());

        await _casoDeUso.EjecutarAsync(idCompania, "test");

        _mockClienteRepositorio.Verify(
            r => r.ConsultarTodosConIntervinienteAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region Construcción de Filtros

    [Fact]
    public async Task EjecutarAsync_ConBusqueda_DeberiaEnviarTextoBusquedaCombinadaEnFiltros()
    {
        var idCompania = Guid.NewGuid();
        var busqueda = "Juan Perez";

        _mockClienteRepositorio
            .Setup(r => r.ConsultarConIntervinienteAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Entidades.Cliente>(), 0));

        await _casoDeUso.EjecutarAsync(idCompania, busqueda, 1, 10);

        _mockClienteRepositorio.Verify(
            r => r.ConsultarConIntervinienteAsync(
                It.Is<ConsultarClientesFiltros>(f =>
                    f.TextoBusquedaCombinada == busqueda &&
                    f.SoloConClienteEnVentas == true &&
                    f.IdCompania == idCompania),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConBusquedaNull_DeberiaEnviarTextoBusquedaCombinadaNullEnFiltros()
    {
        var idCompania = Guid.NewGuid();

        _mockClienteRepositorio
            .Setup(r => r.ConsultarConIntervinienteAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Entidades.Cliente>(), 0));

        await _casoDeUso.EjecutarAsync(idCompania, null, 1, 10);

        _mockClienteRepositorio.Verify(
            r => r.ConsultarConIntervinienteAsync(
                It.Is<ConsultarClientesFiltros>(f =>
                    f.TextoBusquedaCombinada == null &&
                    f.SoloConClienteEnVentas == true &&
                    f.IdCompania == idCompania),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_Siempre_DeberiaEnviarSoloConClienteEnVentasTrue()
    {
        var idCompania = Guid.NewGuid();

        _mockClienteRepositorio
            .Setup(r => r.ConsultarConIntervinienteAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Entidades.Cliente>(), 0));

        await _casoDeUso.EjecutarAsync(idCompania, "test", 1, 10);

        _mockClienteRepositorio.Verify(
            r => r.ConsultarConIntervinienteAsync(
                It.Is<ConsultarClientesFiltros>(f => f.SoloConClienteEnVentas == true),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_Siempre_DeberiaEnviarIdCompaniaEnFiltros()
    {
        var idCompania = Guid.NewGuid();

        _mockClienteRepositorio
            .Setup(r => r.ConsultarConIntervinienteAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Entidades.Cliente>(), 0));

        await _casoDeUso.EjecutarAsync(idCompania, "test", 1, 10);

        _mockClienteRepositorio.Verify(
            r => r.ConsultarConIntervinienteAsync(
                It.Is<ConsultarClientesFiltros>(f => f.IdCompania == idCompania),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region Mapeo

    [Fact]
    public async Task EjecutarAsync_ConClienteConIntervinienteNatural_DeberiaMapearNombreCompleto()
    {
        var idCompania = Guid.NewGuid();
        var cliente = CrearClienteConIntervinienteNatural(idCompania, "Carlos", "Rodriguez", "1111111111");

        _mockClienteRepositorio
            .Setup(r => r.ConsultarConIntervinienteAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Entidades.Cliente> { cliente }, 1));

        var resultado = await _casoDeUso.EjecutarAsync(idCompania, "Carlos", 1, 10);

        Assert.Equal("Carlos Rodriguez", resultado.Datos[0].NombreCompleto);
        Assert.Equal("1111111111", resultado.Datos[0].NumeroIdentificacion);
    }

    [Fact]
    public async Task EjecutarAsync_ConClienteConIntervinienteEmpresa_DeberiaMapearRazonSocial()
    {
        var idCompania = Guid.NewGuid();
        var cliente = CrearClienteConIntervinienteEmpresa(idCompania, "Empresa Test S.A.", "1790099999001");

        _mockClienteRepositorio
            .Setup(r => r.ConsultarConIntervinienteAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Entidades.Cliente> { cliente }, 1));

        var resultado = await _casoDeUso.EjecutarAsync(idCompania, "Empresa", 1, 10);

        Assert.Equal("Empresa Test S.A.", resultado.Datos[0].NombreCompleto);
        Assert.Equal("1790099999001", resultado.Datos[0].NumeroIdentificacion);
    }

    [Fact]
    public async Task EjecutarAsync_ConClienteConIntervinienteNull_DeberiaMapearSinNombre()
    {
        var idCompania = Guid.NewGuid();
        var cliente = CrearClienteSinInterviniente(idCompania);

        _mockClienteRepositorio
            .Setup(r => r.ConsultarConIntervinienteAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Entidades.Cliente> { cliente }, 1));

        var resultado = await _casoDeUso.EjecutarAsync(idCompania, "test", 1, 10);

        Assert.Equal("Sin nombre", resultado.Datos[0].NombreCompleto);
        Assert.Null(resultado.Datos[0].NumeroIdentificacion);
    }

    #endregion

    #region Manejo de Excepciones

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var idCompania = Guid.NewGuid();
        var excepcionOriginal = new InvalidOperationException("Error de prueba");

        _mockClienteRepositorio
            .Setup(r => r.ConsultarConIntervinienteAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcionOriginal);

        var excepcion = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(idCompania, "test", 1, 10));

        Assert.Contains("Error al buscar clientes por contratante/titular", excepcion.Message);
        Assert.Equal(excepcionOriginal, excepcion.InnerException);

        _mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConValidacionDominioExceptionDelRepositorio_DeberiaLoggearYLanzarErrorOperacionExceptionConInnerValidacionDominio()
    {
        var idCompania = Guid.NewGuid();
        var excepcionValidacion = new ValidacionDominioException("Validación fallida");

        _mockClienteRepositorio
            .Setup(r => r.ConsultarConIntervinienteAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcionValidacion);

        var excepcion = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(idCompania, "test", 1, 10));

        Assert.Contains("Error al buscar clientes por contratante/titular", excepcion.Message);
        var inner = Assert.IsType<ValidacionDominioException>(excepcion.InnerException);
        Assert.Equal("Validación fallida", inner.Message);

        _mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>()),
            Times.Once);
    }

    #endregion

    #region Helpers

    private static Entidades.Cliente CrearClienteConIntervinienteNatural(
        Guid idCompania,
        string nombres,
        string apellidos,
        string numeroIdentificacion)
    {
        var interviniente = new Entidades.Interviniente(
            new Entidades.DatosInterviniente(
                IdCompania: idCompania,
                IdCatTipoIdentificacion: "CEDULA",
                NumeroIdentificacion: numeroIdentificacion,
                Nombres: nombres,
                Apellidos: apellidos,
                IdCatProvincia: "PICHINCHA",
                IdCatCiudad: "QUITO",
                Direccion: "Av. Test"),
            "test");

        var configuracion = new Entidades.Cliente.ClienteConfiguracion();
        var cliente = new Entidades.Cliente(interviniente.IdIntervinientes, configuracion, "test");

        EstablecerIntervinienteEnCliente(cliente, interviniente);

        return cliente;
    }

    private static Entidades.Cliente CrearClienteConIntervinienteEmpresa(
        Guid idCompania,
        string razonSocial,
        string numeroIdentificacion)
    {
        var interviniente = new Entidades.Interviniente(
            new Entidades.DatosInterviniente(
                IdCompania: idCompania,
                IdCatTipoIdentificacion: "RUC",
                NumeroIdentificacion: numeroIdentificacion,
                Nombres: null,
                Apellidos: null,
                IdCatProvincia: "PICHINCHA",
                IdCatCiudad: "QUITO",
                Direccion: "Av. Test",
                RazonSocial: razonSocial),
            "test");

        var configuracion = new Entidades.Cliente.ClienteConfiguracion();
        var cliente = new Entidades.Cliente(interviniente.IdIntervinientes, configuracion, "test");

        EstablecerIntervinienteEnCliente(cliente, interviniente);

        return cliente;
    }

    private static Entidades.Cliente CrearClienteSinInterviniente(Guid idCompania)
    {
        var intervinienteId = Guid.NewGuid();
        var configuracion = new Entidades.Cliente.ClienteConfiguracion();
        var cliente = new Entidades.Cliente(intervinienteId, configuracion, "test");

        // No establecer Interviniente (dejar null)
        return cliente;
    }

    private static void EstablecerIntervinienteEnCliente(
        Entidades.Cliente cliente,
        Entidades.Interviniente interviniente)
    {
        var intervinienteProperty = typeof(Entidades.Cliente).GetProperty(
            "Interviniente",
            BindingFlags.Public | BindingFlags.Instance);

        if (intervinienteProperty != null)
        {
            var setter = intervinienteProperty.GetSetMethod(nonPublic: true);
            setter?.Invoke(cliente, new object[] { interviniente });
        }
    }

    #endregion
}
