using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using ClienteEntidad = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUso"/>.
/// </summary>
public class ObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IDependenciasServiciosObtencionDatos> _mockServiciosObtencion;
    private readonly Mock<IDependenciasRepositoriosCertificado> _mockRepositorios;
    private readonly Mock<IDependenciasAdicionalesEnriquecerCertificado> _mockDependenciasAdicionales;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IObtencionDatosClienteServicio> _mockObtencionDatosCliente;
    private readonly Mock<IClienteRepositorio> _mockClienteRepo;
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepo;

    public ObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUsoPruebasUnitarias()
    {
        _mockServiciosObtencion = new Mock<IDependenciasServiciosObtencionDatos>();
        _mockRepositorios = new Mock<IDependenciasRepositoriosCertificado>();
        _mockDependenciasAdicionales = new Mock<IDependenciasAdicionalesEnriquecerCertificado>();
        _mockLogger = new Mock<ILoggerPort>();

        _mockObtencionDatosCliente = new Mock<IObtencionDatosClienteServicio>();
        _mockClienteRepo = new Mock<IClienteRepositorio>();
        _mockIntervinienteRepo = new Mock<IIntervinienteRepositorio>();

        _mockServiciosObtencion
            .Setup(s => s.ObtencionDatosClienteServicio)
            .Returns(_mockObtencionDatosCliente.Object);

        _mockDependenciasAdicionales
            .Setup(d => d.ClienteRepositorio)
            .Returns(_mockClienteRepo.Object);

        _mockRepositorios
            .Setup(r => r.IntervinienteRepositorio)
            .Returns(_mockIntervinienteRepo.Object);
    }

    private ObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUso CrearCasoDeUso() =>
        new(
            _mockServiciosObtencion.Object,
            _mockRepositorios.Object,
            _mockDependenciasAdicionales.Object,
            _mockLogger.Object);

    private static Venta CrearVenta()
    {
        var venta = new Venta
        {
            IdClienteTipoContratante = Guid.NewGuid(),
            IdClienteTipoTitular = Guid.NewGuid()
        };
        return venta;
    }

    private static Interviniente CrearInterviniente(
        string direccion = "Calle 1",
        string correo = "test@test.com",
        string telefono = "0999999999",
        string? celular = null)
    {
        var datos = new DatosInterviniente(
            Guid.NewGuid(),
            "CED",
            "1234567890",
            "Juan",
            "Perez",
            null,
            null,
            direccion,
            Telefono: telefono,
            CorreoElectronico: correo,
            Celular: celular);
        return new Interviniente(datos, "test");
    }

    #region Constructor null checks

    /// <summary>
    /// Verifica que lance excepción cuando serviciosObtencionDatos es null.
    /// </summary>
    [Fact]
    public void Constructor_ConServiciosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUso(
                null!, _mockRepositorios.Object, _mockDependenciasAdicionales.Object, _mockLogger.Object));
        Assert.Equal("serviciosObtencionDatos", ex.ParamName);
    }

    /// <summary>
    /// Verifica que lance excepción cuando repositorios es null.
    /// </summary>
    [Fact]
    public void Constructor_ConRepositoriosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUso(
                _mockServiciosObtencion.Object, null!, _mockDependenciasAdicionales.Object, _mockLogger.Object));
        Assert.Equal("repositorios", ex.ParamName);
    }

    /// <summary>
    /// Verifica que lance excepción cuando dependenciasAdicionales es null.
    /// </summary>
    [Fact]
    public void Constructor_ConDependenciasAdicionalesNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUso(
                _mockServiciosObtencion.Object, _mockRepositorios.Object, null!, _mockLogger.Object));
        Assert.Equal("dependenciasAdicionales", ex.ParamName);
    }

    /// <summary>
    /// Verifica que lance excepción cuando loggerEventGrid es null.
    /// </summary>
    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUso(
                _mockServiciosObtencion.Object, _mockRepositorios.Object, _mockDependenciasAdicionales.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region ObtenerDatosAdicionalesAsync - flujo exitoso

    /// <summary>
    /// Verifica que retorne datos correctos cuando todos los servicios responden correctamente.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_FlujoExitoso_DeberiaRetornarDatosCompletos()
    {
        var casoDeUso = CrearCasoDeUso();
        var venta = CrearVenta();

        var datosContratante = new DatosCliente { Nombres = "Maria", Apellidos = "Lopez" };
        var datosTitular = new DatosCliente { NombresCompletos = "Juan Perez" };

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(venta.IdClienteTipoContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosContratante);

        var idIntervinienteContratante = Guid.NewGuid();
        var clienteContratante = CrearClienteConInterviniente(idIntervinienteContratante);
        _mockClienteRepo
            .Setup(r => r.ObtenerPorIdAsync(venta.IdClienteTipoContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteContratante);

        var intervinienteContratante = CrearInterviniente(
            direccion: "Av. Principal 123",
            correo: "solicitante@mail.com");
        _mockIntervinienteRepo
            .Setup(r => r.ObtenerPorIdAsync(idIntervinienteContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(intervinienteContratante);

        var idIntervinienteTitular = Guid.NewGuid();
        var clienteTitular = CrearClienteConInterviniente(idIntervinienteTitular);
        _mockClienteRepo
            .Setup(r => r.ObtenerPorIdAsync(venta.IdClienteTipoTitular, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteTitular);

        var intervinienteTitular = CrearInterviniente(
            correo: "titular@mail.com",
            telefono: "0998765432",
            celular: "0991234567");
        _mockIntervinienteRepo
            .Setup(r => r.ObtenerPorIdAsync(idIntervinienteTitular, It.IsAny<CancellationToken>()))
            .ReturnsAsync(intervinienteTitular);

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(venta, datosTitular);

        Assert.NotNull(resultado);
        Assert.Same(datosContratante, resultado.DatosContratante);
        Assert.Equal("Juan Perez", resultado.AseguradoNombresCompletos);
        Assert.Equal("titular@mail.com", resultado.AseguradoEmail);
        Assert.Equal("0991234567", resultado.AseguradoTelefono);
        Assert.Equal("Av. Principal 123", resultado.SolicitanteDireccion);
        Assert.Equal("solicitante@mail.com", resultado.SolicitanteEmail);
    }

    #endregion

    #region ObtenerNombresCompletosAsegurado

    /// <summary>
    /// Cuando el titular tiene NombresCompletos, debería usar ese valor.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_TitularConNombresCompletos_DeberiaUsarlos()
    {
        var casoDeUso = CrearCasoDeUso();
        var venta = CrearVenta();
        var datosTitular = new DatosCliente { NombresCompletos = "Carlos García Pérez" };

        ConfigurarClienteYContratanteBasico(venta);

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(venta, datosTitular);

        Assert.Equal("Carlos García Pérez", resultado.AseguradoNombresCompletos);
    }

    /// <summary>
    /// Cuando el titular no tiene NombresCompletos pero sí Nombres y Apellidos, debería concatenarlos.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_TitularSinNombresCompletosConNombresYApellidos_DeberiaConcatenar()
    {
        var casoDeUso = CrearCasoDeUso();
        var venta = CrearVenta();
        var datosTitular = new DatosCliente { Nombres = "Carlos", Apellidos = "García" };

        ConfigurarClienteYContratanteBasico(venta);

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(venta, datosTitular);

        Assert.Equal("Carlos García", resultado.AseguradoNombresCompletos);
    }

    /// <summary>
    /// Cuando el titular solo tiene Nombres (sin Apellidos), debería retornar solo los nombres.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_TitularSoloConNombres_DeberiaRetornarNombres()
    {
        var casoDeUso = CrearCasoDeUso();
        var venta = CrearVenta();
        var datosTitular = new DatosCliente { Nombres = "Carlos" };

        ConfigurarClienteYContratanteBasico(venta);

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(venta, datosTitular);

        Assert.Equal("Carlos", resultado.AseguradoNombresCompletos);
    }

    /// <summary>
    /// Cuando el titular solo tiene Apellidos, debería retornar solo los apellidos.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_TitularSoloConApellidos_DeberiaRetornarApellidos()
    {
        var casoDeUso = CrearCasoDeUso();
        var venta = CrearVenta();
        var datosTitular = new DatosCliente { Apellidos = "García" };

        ConfigurarClienteYContratanteBasico(venta);

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(venta, datosTitular);

        Assert.Equal("García", resultado.AseguradoNombresCompletos);
    }

    /// <summary>
    /// Cuando el titular no tiene ningún dato de nombre, debería retornar null.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_TitularSinNombres_DeberiaRetornarNull()
    {
        var casoDeUso = CrearCasoDeUso();
        var venta = CrearVenta();
        var datosTitular = new DatosCliente();

        ConfigurarClienteYContratanteBasico(venta);

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(venta, datosTitular);

        Assert.Null(resultado.AseguradoNombresCompletos);
    }

    /// <summary>
    /// Cuando NombresCompletos es vacío pero Nombres y Apellidos existen, debería concatenar.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_NombresCompletosVacioConNombresYApellidos_DeberiaConcatenar()
    {
        var casoDeUso = CrearCasoDeUso();
        var venta = CrearVenta();
        var datosTitular = new DatosCliente
        {
            NombresCompletos = "   ",
            Nombres = "Juan",
            Apellidos = "Perez"
        };

        ConfigurarClienteYContratanteBasico(venta);

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(venta, datosTitular);

        Assert.Equal("Juan Perez", resultado.AseguradoNombresCompletos);
    }

    #endregion

    #region ObtenerDatosIntervinientePorClienteAsync (contratante)

    /// <summary>
    /// Cuando el cliente contratante es null, dirección y email del solicitante deben ser null.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_ClienteContratanteNull_SolicitanteDatosNull()
    {
        var casoDeUso = CrearCasoDeUso();
        var venta = CrearVenta();
        var datosTitular = new DatosCliente { NombresCompletos = "Test" };

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DatosCliente());

        _mockClienteRepo
            .Setup(r => r.ObtenerPorIdAsync(venta.IdClienteTipoContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ClienteEntidad?)null);

        ConfigurarClienteTitularBasico(venta);

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(venta, datosTitular);

        Assert.Null(resultado.SolicitanteDireccion);
        Assert.Null(resultado.SolicitanteEmail);
    }

    /// <summary>
    /// Cuando el cliente contratante tiene IdIntervinientes vacío, dirección y email deben ser null.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_ContratanteIdIntervinientesVacio_SolicitanteDatosNull()
    {
        var casoDeUso = CrearCasoDeUso();
        var venta = CrearVenta();
        var datosTitular = new DatosCliente { NombresCompletos = "Test" };

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DatosCliente());

        var clienteConIntervinienteVacio = CrearClienteConInterviniente(Guid.Empty);
        _mockClienteRepo
            .Setup(r => r.ObtenerPorIdAsync(venta.IdClienteTipoContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteConIntervinienteVacio);

        ConfigurarClienteTitularBasico(venta);

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(venta, datosTitular);

        Assert.Null(resultado.SolicitanteDireccion);
        Assert.Null(resultado.SolicitanteEmail);
    }

    /// <summary>
    /// Cuando el interviniente del contratante es null, dirección y email deben ser null.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_IntervinienteContratanteNull_SolicitanteDatosNull()
    {
        var casoDeUso = CrearCasoDeUso();
        var venta = CrearVenta();
        var datosTitular = new DatosCliente { NombresCompletos = "Test" };

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DatosCliente());

        var idInterviniente = Guid.NewGuid();
        var cliente = CrearClienteConInterviniente(idInterviniente);
        _mockClienteRepo
            .Setup(r => r.ObtenerPorIdAsync(venta.IdClienteTipoContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockIntervinienteRepo
            .Setup(r => r.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Interviniente?)null);

        ConfigurarClienteTitularBasico(venta);

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(venta, datosTitular);

        Assert.Null(resultado.SolicitanteDireccion);
        Assert.Null(resultado.SolicitanteEmail);
    }

    #endregion

    #region ObtenerDatosContactoIntervinientePorClienteAsync (titular)

    /// <summary>
    /// Cuando el titular tiene celular, debería usarlo como teléfono.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_TitularConCelular_DeberiaUsarCelular()
    {
        var casoDeUso = CrearCasoDeUso();
        var venta = CrearVenta();
        var datosTitular = new DatosCliente { NombresCompletos = "Test" };

        ConfigurarContratanteBasico(venta);

        var idIntervinienteTitular = Guid.NewGuid();
        var clienteTitular = CrearClienteConInterviniente(idIntervinienteTitular);
        _mockClienteRepo
            .Setup(r => r.ObtenerPorIdAsync(venta.IdClienteTipoTitular, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteTitular);

        var intervinienteTitular = CrearInterviniente(
            telefono: "023456789",
            celular: "0991112233");
        _mockIntervinienteRepo
            .Setup(r => r.ObtenerPorIdAsync(idIntervinienteTitular, It.IsAny<CancellationToken>()))
            .ReturnsAsync(intervinienteTitular);

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(venta, datosTitular);

        Assert.Equal("0991112233", resultado.AseguradoTelefono);
    }

    /// <summary>
    /// Cuando el titular NO tiene celular, debería usar el teléfono fijo.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_TitularSinCelular_DeberiaUsarTelefono()
    {
        var casoDeUso = CrearCasoDeUso();
        var venta = CrearVenta();
        var datosTitular = new DatosCliente { NombresCompletos = "Test" };

        ConfigurarContratanteBasico(venta);

        var idIntervinienteTitular = Guid.NewGuid();
        var clienteTitular = CrearClienteConInterviniente(idIntervinienteTitular);
        _mockClienteRepo
            .Setup(r => r.ObtenerPorIdAsync(venta.IdClienteTipoTitular, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteTitular);

        var intervinienteTitular = CrearInterviniente(
            telefono: "023456789");
        _mockIntervinienteRepo
            .Setup(r => r.ObtenerPorIdAsync(idIntervinienteTitular, It.IsAny<CancellationToken>()))
            .ReturnsAsync(intervinienteTitular);

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(venta, datosTitular);

        Assert.Equal("023456789", resultado.AseguradoTelefono);
    }

    /// <summary>
    /// Cuando el cliente titular es null, email/teléfono/ciudad deben ser null.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_ClienteTitularNull_DatosContactoNull()
    {
        var casoDeUso = CrearCasoDeUso();
        var venta = CrearVenta();
        var datosTitular = new DatosCliente { NombresCompletos = "Test" };

        ConfigurarContratanteBasico(venta);

        _mockClienteRepo
            .Setup(r => r.ObtenerPorIdAsync(venta.IdClienteTipoTitular, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ClienteEntidad?)null);

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(venta, datosTitular);

        Assert.Null(resultado.AseguradoEmail);
        Assert.Null(resultado.AseguradoTelefono);
        Assert.Null(resultado.AseguradoCiudad);
    }

    /// <summary>
    /// Cuando el interviniente del titular es null, email/teléfono/ciudad deben ser null.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_IntervinienteTitularNull_DatosContactoNull()
    {
        var casoDeUso = CrearCasoDeUso();
        var venta = CrearVenta();
        var datosTitular = new DatosCliente { NombresCompletos = "Test" };

        ConfigurarContratanteBasico(venta);

        var idIntervinienteTitular = Guid.NewGuid();
        var clienteTitular = CrearClienteConInterviniente(idIntervinienteTitular);
        _mockClienteRepo
            .Setup(r => r.ObtenerPorIdAsync(venta.IdClienteTipoTitular, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteTitular);

        _mockIntervinienteRepo
            .Setup(r => r.ObtenerPorIdAsync(idIntervinienteTitular, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Interviniente?)null);

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(venta, datosTitular);

        Assert.Null(resultado.AseguradoEmail);
        Assert.Null(resultado.AseguradoTelefono);
        Assert.Null(resultado.AseguradoCiudad);
    }

    #endregion

    #region Manejo de excepciones

    /// <summary>
    /// Cuando hay una excepción general, debería retornar datos vacíos y loguear el error.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_CuandoExcepcion_DeberiaRetornarDatosVacios()
    {
        var casoDeUso = CrearCasoDeUso();
        var venta = CrearVenta();
        var datosTitular = new DatosCliente { NombresCompletos = "Test" };

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(venta, datosTitular);

        Assert.NotNull(resultado);
        Assert.Null(resultado.DatosContratante);
        Assert.Null(resultado.AseguradoNombresCompletos);
        Assert.Null(resultado.AseguradoEmail);
        Assert.Null(resultado.AseguradoTelefono);
        Assert.Null(resultado.AseguradoCiudad);
        Assert.Null(resultado.AseguradoIdentificacion);
        Assert.Null(resultado.SolicitanteDireccion);
        Assert.Null(resultado.SolicitanteEmail);

        _mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<Exception>()),
            Times.Once);
    }

    /// <summary>
    /// Cuando falla ObtenerDatosIntervinientePorClienteAsync del contratante, debería capturar y loguear.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_ExcepcionEnObtenerIntervinienteContratante_SolicitanteNull()
    {
        var casoDeUso = CrearCasoDeUso();
        var venta = CrearVenta();
        var datosTitular = new DatosCliente { NombresCompletos = "Test" };

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DatosCliente());

        _mockClienteRepo
            .Setup(r => r.ObtenerPorIdAsync(venta.IdClienteTipoContratante, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error repo"));

        ConfigurarClienteTitularBasico(venta);

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(venta, datosTitular);

        Assert.Null(resultado.SolicitanteDireccion);
        Assert.Null(resultado.SolicitanteEmail);
    }

    /// <summary>
    /// Cuando falla ObtenerDatosContactoIntervinientePorClienteAsync del titular, debería capturar y loguear.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_ExcepcionEnObtenerIntervinienteTitular_DatosContactoNull()
    {
        var casoDeUso = CrearCasoDeUso();
        var venta = CrearVenta();
        var datosTitular = new DatosCliente { NombresCompletos = "Test" };

        ConfigurarContratanteBasico(venta);

        _mockClienteRepo
            .Setup(r => r.ObtenerPorIdAsync(venta.IdClienteTipoTitular, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error repo"));

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(venta, datosTitular);

        Assert.Null(resultado.AseguradoEmail);
        Assert.Null(resultado.AseguradoTelefono);
        Assert.Null(resultado.AseguradoCiudad);
    }

    #endregion

    #region Helpers

    private static ClienteEntidad CrearClienteConInterviniente(Guid idInterviniente)
    {
        var config = new ClienteEntidad.ClienteConfiguracion();

        if (idInterviniente == Guid.Empty)
        {
            var clienteVacio = new ClienteEntidad(
                Guid.NewGuid(), config, "test");
            return clienteVacio;
        }

        return new ClienteEntidad(idInterviniente, config, "test");
    }

    private void ConfigurarClienteYContratanteBasico(Venta venta)
    {
        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DatosCliente());

        _mockClienteRepo
            .Setup(r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) =>
            {
                var idInterviniente = Guid.NewGuid();
                var cliente = CrearClienteConInterviniente(idInterviniente);
                _mockIntervinienteRepo
                    .Setup(r => r.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(CrearInterviniente());
                return cliente;
            });
    }

    private void ConfigurarContratanteBasico(Venta venta)
    {
        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DatosCliente());

        var idIntervinienteContratante = Guid.NewGuid();
        var clienteContratante = CrearClienteConInterviniente(idIntervinienteContratante);
        _mockClienteRepo
            .Setup(r => r.ObtenerPorIdAsync(venta.IdClienteTipoContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteContratante);

        _mockIntervinienteRepo
            .Setup(r => r.ObtenerPorIdAsync(idIntervinienteContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearInterviniente());
    }

    private void ConfigurarClienteTitularBasico(Venta venta)
    {
        var idIntervinienteTitular = Guid.NewGuid();
        var clienteTitular = CrearClienteConInterviniente(idIntervinienteTitular);
        _mockClienteRepo
            .Setup(r => r.ObtenerPorIdAsync(venta.IdClienteTipoTitular, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteTitular);

        _mockIntervinienteRepo
            .Setup(r => r.ObtenerPorIdAsync(idIntervinienteTitular, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearInterviniente());
    }

    #endregion
}
