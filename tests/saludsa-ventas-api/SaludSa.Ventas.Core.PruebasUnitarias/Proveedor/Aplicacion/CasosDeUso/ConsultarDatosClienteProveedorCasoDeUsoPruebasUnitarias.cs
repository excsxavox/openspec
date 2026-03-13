using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using ClienteEntidad = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Proveedor.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarDatosClienteProveedorCasoDeUso"/>.
/// </summary>
public class ConsultarDatosClienteProveedorCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IContactoRepositorio> _mockContactoRepositorio;
    private readonly Mock<IVentaRepositorio> _mockVentaRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ConsultarDatosClienteProveedorCasoDeUsoPruebasUnitarias()
    {
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockContactoRepositorio = new Mock<IContactoRepositorio>();
        _mockVentaRepositorio = new Mock<IVentaRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    private ConsultarDatosClienteProveedorCasoDeUso CrearCasoDeUso() =>
        new(
            _mockIntervinienteRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockContactoRepositorio.Object,
            _mockVentaRepositorio.Object,
            _mockLogger.Object);

    private static Interviniente CrearInterviniente(string numeroIdentificacion = "1234567890")
    {
        var datos = new DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "CED",
            NumeroIdentificacion: numeroIdentificacion,
            Nombres: "Juan",
            Apellidos: "Perez",
            IdCatProvincia: null,
            IdCatCiudad: null,
            Direccion: "Calle 1",
            Telefono: "0991234567",
            CorreoElectronico: "juan@mail.com");
        return new Interviniente(datos, "test");
    }

    private static ClienteEntidad CrearCliente(Guid idIntervinientes)
    {
        var config = new ClienteEntidad.ClienteConfiguracion();
        return new ClienteEntidad(idIntervinientes, config, "test");
    }

    /// <summary>
    /// Crea un cliente de prueba con IdClientes específico (para mocks donde se consulta por IdClientes).
    /// </summary>
    private static ClienteEntidad CrearClienteConId(Guid idCliente, Guid idIntervinientes)
    {
        var cliente = CrearCliente(idIntervinientes);
        var propiedad = typeof(ClienteEntidad).GetProperty(
            nameof(ClienteEntidad.IdClientes),
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        propiedad?.GetSetMethod(nonPublic: true)?.Invoke(cliente, new object[] { idCliente });
        return cliente;
    }

    private static Contacto CrearContacto(Guid idClientes)
    {
        var config = new Contacto.ContactoConfiguracion
        {
            IdCatTipoContacto = "CONTACTO",
            Identificacion = "0987654321",
            Nombres = "Maria",
            Apellidos = "Lopez",
            Correo = "maria@mail.com",
            Telefonos = "0987654321"
        };
        return new Contacto(idClientes, config, "test");
    }

    #region Constructor

    [Fact]
    public void Constructor_ConIntervinienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDatosClienteProveedorCasoDeUso(
                null!,
                _mockClienteRepositorio.Object,
                _mockContactoRepositorio.Object,
                _mockVentaRepositorio.Object,
                _mockLogger.Object));
        Assert.Equal("intervinienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDatosClienteProveedorCasoDeUso(
                _mockIntervinienteRepositorio.Object,
                null!,
                _mockContactoRepositorio.Object,
                _mockVentaRepositorio.Object,
                _mockLogger.Object));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConContactoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDatosClienteProveedorCasoDeUso(
                _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object,
                null!,
                _mockVentaRepositorio.Object,
                _mockLogger.Object));
        Assert.Equal("contactoRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConVentaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDatosClienteProveedorCasoDeUso(
                _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockContactoRepositorio.Object,
                null!,
                _mockLogger.Object));
        Assert.Equal("ventaRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDatosClienteProveedorCasoDeUso(
                _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockContactoRepositorio.Object,
                _mockVentaRepositorio.Object,
                null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region EjecutarAsync - Validaciones de request

    [Fact]
    public async Task EjecutarAsync_ConRequestNull_DeberiaLanzarArgumentNullException()
    {
        var casoDeUso = CrearCasoDeUso();

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            casoDeUso.EjecutarAsync(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EjecutarAsync_ConNumeroIdentificacionVacioOBlanco_DeberiaLanzarArgumentException(string numeroIdentificacion)
    {
        var casoDeUso = CrearCasoDeUso();
        var request = new ConsultarDatosClienteProveedorRequest(numeroIdentificacion);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            casoDeUso.EjecutarAsync(request));
    }

    #endregion

    #region EjecutarAsync - Flujo principal

    [Fact]
    public async Task EjecutarAsync_CuandoIntervinienteEsNull_DeberiaRetornarNull()
    {
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Interviniente?)null);

        var casoDeUso = CrearCasoDeUso();
        var request = new ConsultarDatosClienteProveedorRequest("1234567890");

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoIntervinienteEstaInactivo_DeberiaRetornarNull()
    {
        var interviniente = CrearInterviniente();
        interviniente.Eliminar("test");

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        var casoDeUso = CrearCasoDeUso();
        var request = new ConsultarDatosClienteProveedorRequest("1234567890");

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoClienteEsNull_DeberiaRetornarNull()
    {
        var interviniente = CrearInterviniente();

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ClienteEntidad?)null);

        var casoDeUso = CrearCasoDeUso();
        var request = new ConsultarDatosClienteProveedorRequest("1234567890");

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoClienteEstaInactivo_DeberiaRetornarNull()
    {
        var interviniente = CrearInterviniente();
        var cliente = CrearCliente(interviniente.IdIntervinientes);
        cliente.Eliminar("test");

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        var casoDeUso = CrearCasoDeUso();
        var request = new ConsultarDatosClienteProveedorRequest("1234567890");

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_SinContactos_DeberiaRetornarDatosDelInterviniente()
    {
        var interviniente = CrearInterviniente("1234567890");
        var cliente = CrearCliente(interviniente.IdIntervinientes);

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<Guid>(), It.IsAny<ConsultarContactosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        var casoDeUso = CrearCasoDeUso();
        var request = new ConsultarDatosClienteProveedorRequest("1234567890");

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal("1234567890", resultado.NumeroIdentificacion);
    }

    [Fact]
    public async Task EjecutarAsync_ConContactoActivo_DeberiaRetornarDatosDelContacto()
    {
        var interviniente = CrearInterviniente("1234567890");
        var cliente = CrearCliente(interviniente.IdIntervinientes);
        var contacto = CrearContacto(cliente.IdClientes);

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<Guid>(), It.IsAny<ConsultarContactosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto> { contacto });

        var casoDeUso = CrearCasoDeUso();
        var request = new ConsultarDatosClienteProveedorRequest("1234567890");

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(contacto.Correo, resultado.Correo);
        Assert.Equal(contacto.Telefonos, resultado.Telefonos);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoRepositorioLanzaExcepcion_DeberiaLanzarErrorOperacionException()
    {
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de base de datos"));

        var casoDeUso = CrearCasoDeUso();
        var request = new ConsultarDatosClienteProveedorRequest("1234567890");

        await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            casoDeUso.EjecutarAsync(request));

        _mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<Exception>()),
            Times.Once);
    }

    #endregion

    #region ObtenerContactoVentaClienteAsync

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task ObtenerContactoVentaClienteAsync_ConIdContratoAffinityInvalido_DeberiaLanzarArgumentException(long idContratoAffinity)
    {
        var casoDeUso = CrearCasoDeUso();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            casoDeUso.ObtenerContactoVentaClienteAsync(idContratoAffinity));
    }

    [Fact]
    public async Task ObtenerContactoVentaClienteAsync_CuandoVentaEsNull_DeberiaRetornarNull()
    {
        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdContratoAffinityAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Venta?)null);

        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.ObtenerContactoVentaClienteAsync(303794);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerContactoVentaClienteAsync_CuandoClienteEsNull_DeberiaRetornarNull()
    {
        var venta = new Venta
        {
            IdContratoAffinity = 303794,
            IdClienteTipoTitular = Guid.NewGuid()
        };

        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdContratoAffinityAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(venta);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ClienteEntidad?)null);

        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.ObtenerContactoVentaClienteAsync(303794);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerContactoVentaClienteAsync_CuandoClienteEstaInactivo_DeberiaRetornarNull()
    {
        var idCliente = Guid.NewGuid();
        var venta = new Venta
        {
            IdContratoAffinity = 303794,
            IdClienteTipoTitular = idCliente
        };
        var cliente = CrearCliente(Guid.NewGuid());
        cliente.Eliminar("test");

        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdContratoAffinityAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(venta);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.ObtenerContactoVentaClienteAsync(303794);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerContactoVentaClienteAsync_SinContactosActivos_DeberiaRetornarNull()
    {
        var idCliente = Guid.NewGuid();
        var venta = new Venta
        {
            IdContratoAffinity = 303794,
            IdClienteTipoTitular = idCliente
        };
        var cliente = CrearCliente(Guid.NewGuid());

        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdContratoAffinityAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(venta);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<Guid>(), It.IsAny<ConsultarContactosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.ObtenerContactoVentaClienteAsync(303794);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerContactoVentaClienteAsync_ConContactoActivo_DeberiaRetornarContactoVentaClienteResponse()
    {
        var idCliente = Guid.NewGuid();
        var venta = new Venta
        {
            IdContratoAffinity = 303794,
            IdClienteTipoTitular = idCliente
        };
        var cliente = CrearCliente(Guid.NewGuid());
        var contacto = CrearContacto(idCliente);

        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdContratoAffinityAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(venta);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<Guid>(), It.IsAny<ConsultarContactosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto> { contacto });

        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.ObtenerContactoVentaClienteAsync(303794);

        Assert.NotNull(resultado);
        Assert.Equal(303794L, resultado.IdContratoAffinity);
        Assert.Equal(contacto.Correo, resultado.Correo);
        Assert.Equal(contacto.Telefonos, resultado.Telefonos);
    }

    [Fact]
    public async Task ObtenerContactoVentaClienteAsync_CuandoRepositorioLanzaExcepcion_DeberiaLanzarErrorOperacionException()
    {
        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdContratoAffinityAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de base de datos"));

        var casoDeUso = CrearCasoDeUso();

        await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            casoDeUso.ObtenerContactoVentaClienteAsync(303794));

        _mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<Exception>()),
            Times.Once);
    }

    #endregion
}
