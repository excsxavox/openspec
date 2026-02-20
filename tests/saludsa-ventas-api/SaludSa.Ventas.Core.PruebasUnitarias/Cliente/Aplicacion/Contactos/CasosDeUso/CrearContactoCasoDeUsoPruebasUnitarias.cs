using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Entidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.Contactos.CasosDeUso;

/// <summary>
/// Pruebas unitarias para CrearContactoCasoDeUso.
/// </summary>
public class CrearContactoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IContactoRepositorio> _mockRepositorio;
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly CrearContactoCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias para CrearContactoCasoDeUso.
    /// </summary>
    public CrearContactoCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IContactoRepositorio>();
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new CrearContactoCasoDeUso(
            _mockRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearContactoCasoDeUso(null!, _mockClienteRepositorio.Object, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearContactoCasoDeUso(_mockRepositorio.Object, null!, _mockLogger.Object));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearContactoCasoDeUso(_mockRepositorio.Object, _mockClienteRepositorio.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConDatosValidos_DeberiaRetornarExito()
    {
        var idCliente = Guid.NewGuid();
        var request = new CrearContactoRequest(
            IdClientes: idCliente,
            IdCatTipoContacto: "CONTACTO",
            Identificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Perez",
            Correo: "juan@test.com",
            Telefonos: "0999999999");

        var cliente = new Entidades.Cliente(
            Guid.NewGuid(),
            new Entidades.Cliente.ClienteConfiguracion { IdCatGenero = "MASCULINO" },
            "test");

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockRepositorio
            .Setup(r => r.CrearAsync(It.IsAny<Contacto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Contacto c, CancellationToken _) => c);

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(idCliente, resultado.Valor.IdClientes);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdentificacionVacia_DeberiaRetornarFallo()
    {
        var request = new CrearContactoRequest(
            IdClientes: Guid.NewGuid(),
            IdCatTipoContacto: "CONTACTO",
            Identificacion: "",
            Nombres: "Juan",
            Apellidos: "Perez",
            Correo: "juan@test.com",
            Telefonos: "0999999999");

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("identificación es requerida", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConNombresVacios_DeberiaRetornarFallo()
    {
        var request = new CrearContactoRequest(
            IdClientes: Guid.NewGuid(),
            IdCatTipoContacto: "CONTACTO",
            Identificacion: "1234567890",
            Nombres: "",
            Apellidos: "Perez",
            Correo: "juan@test.com",
            Telefonos: "0999999999");

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("nombres son requeridos", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConApellidosVacios_DeberiaRetornarFallo()
    {
        var request = new CrearContactoRequest(
            IdClientes: Guid.NewGuid(),
            IdCatTipoContacto: "CONTACTO",
            Identificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "",
            Correo: "juan@test.com",
            Telefonos: "0999999999");

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("apellidos son requeridos", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConCorreoVacio_DeberiaRetornarFallo()
    {
        var request = new CrearContactoRequest(
            IdClientes: Guid.NewGuid(),
            IdCatTipoContacto: "CONTACTO",
            Identificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Perez",
            Correo: "",
            Telefonos: "0999999999");

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("correo es requerido", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConTelefonoVacio_DeberiaRetornarFallo()
    {
        var request = new CrearContactoRequest(
            IdClientes: Guid.NewGuid(),
            IdCatTipoContacto: "CONTACTO",
            Identificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Perez",
            Correo: "juan@test.com",
            Telefonos: "");

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("teléfono es requerido", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConTipoContactoVacio_DeberiaRetornarFallo()
    {
        var request = new CrearContactoRequest(
            IdClientes: Guid.NewGuid(),
            IdCatTipoContacto: "",
            Identificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Perez",
            Correo: "juan@test.com",
            Telefonos: "0999999999");

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("IdCatTipoContacto es requerido", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConClienteNoExistente_DeberiaRetornarFallo()
    {
        var idCliente = Guid.NewGuid();
        var request = new CrearContactoRequest(
            IdClientes: idCliente,
            IdCatTipoContacto: "CONTACTO",
            Identificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Perez",
            Correo: "juan@test.com",
            Telefonos: "0999999999");

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Cliente?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró el cliente", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConClienteInactivo_DeberiaRetornarFallo()
    {
        var idCliente = Guid.NewGuid();
        var request = new CrearContactoRequest(
            IdClientes: idCliente,
            IdCatTipoContacto: "CONTACTO",
            Identificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Perez",
            Correo: "juan@test.com",
            Telefonos: "0999999999");

        var clienteInactivo = new Entidades.Cliente(
            Guid.NewGuid(),
            new Entidades.Cliente.ClienteConfiguracion { IdCatGenero = "MASCULINO" },
            "test");
        clienteInactivo.Eliminar("test");

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteInactivo);

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("cliente está inactivo", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaRetornarFallo()
    {
        var idCliente = Guid.NewGuid();
        var request = new CrearContactoRequest(
            IdClientes: idCliente,
            IdCatTipoContacto: "CONTACTO",
            Identificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Perez",
            Correo: "juan@test.com",
            Telefonos: "0999999999");

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al crear contacto", resultado.Error);
    }
}
