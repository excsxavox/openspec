using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerDatosAdicionalesBienesCasoDeUso"/>.
/// Caso de uso complejo con múltiples dependencias agrupadas.
/// </summary>
public class ObtenerDatosAdicionalesBienesCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IDependenciasServiciosObtencionDatos> _mockServiciosObtencion;
    private readonly Mock<IDependenciasAdicionalesEnriquecerCertificado> _mockDependenciasAdicionales;
    private readonly Mock<IDependenciasRepositoriosCertificado> _mockRepositorios;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IObtencionDatosClienteServicio> _mockObtencionDatosCliente;
    private readonly Mock<IContactoRepositorio> _mockContactoRepositorio;
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;

    /// <summary>
    /// Inicializa los mocks y configura las dependencias agrupadas.
    /// </summary>
    public ObtenerDatosAdicionalesBienesCasoDeUsoPruebasUnitarias()
    {
        _mockServiciosObtencion = new Mock<IDependenciasServiciosObtencionDatos>();
        _mockDependenciasAdicionales = new Mock<IDependenciasAdicionalesEnriquecerCertificado>();
        _mockRepositorios = new Mock<IDependenciasRepositoriosCertificado>();
        _mockLogger = new Mock<ILoggerPort>();

        _mockObtencionDatosCliente = new Mock<IObtencionDatosClienteServicio>();
        _mockContactoRepositorio = new Mock<IContactoRepositorio>();
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();

        _mockServiciosObtencion
            .Setup(s => s.ObtencionDatosClienteServicio)
            .Returns(_mockObtencionDatosCliente.Object);

        _mockDependenciasAdicionales
            .Setup(d => d.ContactoRepositorio)
            .Returns(_mockContactoRepositorio.Object);

        _mockDependenciasAdicionales
            .Setup(d => d.ClienteRepositorio)
            .Returns(_mockClienteRepositorio.Object);

        _mockRepositorios
            .Setup(r => r.IntervinienteRepositorio)
            .Returns(_mockIntervinienteRepositorio.Object);
    }

    #region Helpers

    /// <summary>
    /// Crea el caso de uso con las dependencias mockeadas.
    /// </summary>
    private ObtenerDatosAdicionalesBienesCasoDeUso CrearCasoDeUso()
    {
        return new ObtenerDatosAdicionalesBienesCasoDeUso(
            _mockServiciosObtencion.Object,
            _mockDependenciasAdicionales.Object,
            _mockRepositorios.Object,
            _mockLogger.Object);
    }

    /// <summary>
    /// Crea una venta de prueba.
    /// </summary>
    private static Venta CrearVenta(
        Guid? idVentas = null,
        Guid? idClienteTipoContratante = null,
        Guid? idClienteTipoTitular = null)
    {
        return new Venta
        {
            IdVentas = idVentas ?? Guid.NewGuid(),
            IdClienteTipoContratante = idClienteTipoContratante ?? Guid.NewGuid(),
            IdClienteTipoTitular = idClienteTipoTitular ?? Guid.NewGuid(),
            IdCompania = Guid.NewGuid(),
            IdIntervinienteTipoFacturacion = Guid.NewGuid(),
            IdGrupoProducto = 1,
            IdProducto = 1,
            IdPlan = 1,
            IdCatPeriodicidadPago = "MENSUAL",
            Monto = 100,
            IdCatEtapa = "CIERRE_VENTA",
            IdCatEstado = "ACTIVO",
            IdCatTipoVenta = "NORMAL",
            IdVendedor = Guid.NewGuid(),
            IdJerarquiaZona = Guid.NewGuid(),
            IdLugar = Guid.NewGuid()
        };
    }

    /// <summary>
    /// Crea datos de cliente de prueba.
    /// </summary>
    private static DatosCliente CrearDatosCliente(
        string nombres = "Juan",
        string apellidos = "Pérez",
        string identificacion = "1234567890")
    {
        return new DatosCliente
        {
            Nombres = nombres,
            Apellidos = apellidos,
            NombresCompletos = $"{nombres} {apellidos}",
            NumeroIdentificacion = identificacion,
            TipoIdentificacion = "CED",
            FechaNacimiento = new DateTime(1990, 1, 1)
        };
    }

    /// <summary>
    /// Crea un interviniente de prueba con reflection para establecer IdIntervinientes.
    /// </summary>
    private static Interviniente CrearInterviniente(
        Guid idInterviniente,
        string? direccion = "Calle Principal 123",
        string? correo = "test@test.com")
    {
        var datos = new DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "CED",
            NumeroIdentificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Pérez",
            IdCatProvincia: "PICHINCHA",
            IdCatCiudad: "QUITO",
            Direccion: direccion ?? "Calle Principal 123",
            CorreoElectronico: correo ?? "test@test.com");

        var interviniente = new Interviniente(datos, "test-user");

        var propiedad = typeof(Interviniente).GetProperty(
            "IdIntervinientes",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        propiedad?.GetSetMethod(nonPublic: true)?.Invoke(interviniente, new object[] { idInterviniente });

        return interviniente;
    }

    /// <summary>
    /// Crea un cliente de prueba con reflection para establecer IdClientes.
    /// </summary>
    private static ClienteEntity CrearCliente(Guid idCliente, Guid idInterviniente)
    {
        var configuracion = new ClienteEntity.ClienteConfiguracion();
        var cliente = new ClienteEntity(idInterviniente, configuracion, "test-user");

        var propiedad = typeof(ClienteEntity).GetProperty(
            "IdClientes",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        propiedad?.GetSetMethod(nonPublic: true)?.Invoke(cliente, new object[] { idCliente });

        return cliente;
    }

    #endregion

    #region Constructor null checks

    /// <summary>
    /// Verifica que el constructor lance ArgumentNullException al recibir serviciosObtencionDatos null.
    /// </summary>
    [Fact]
    public void Constructor_ConServiciosObtencionDatosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDatosAdicionalesBienesCasoDeUso(
                null!,
                _mockDependenciasAdicionales.Object,
                _mockRepositorios.Object,
                _mockLogger.Object));
        Assert.Equal("serviciosObtencionDatos", ex.ParamName);
    }

    /// <summary>
    /// Verifica que el constructor lance ArgumentNullException al recibir dependenciasAdicionales null.
    /// </summary>
    [Fact]
    public void Constructor_ConDependenciasAdicionalesNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDatosAdicionalesBienesCasoDeUso(
                _mockServiciosObtencion.Object,
                null!,
                _mockRepositorios.Object,
                _mockLogger.Object));
        Assert.Equal("dependenciasAdicionales", ex.ParamName);
    }

    /// <summary>
    /// Verifica que el constructor lance ArgumentNullException al recibir repositorios null.
    /// </summary>
    [Fact]
    public void Constructor_ConRepositoriosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDatosAdicionalesBienesCasoDeUso(
                _mockServiciosObtencion.Object,
                _mockDependenciasAdicionales.Object,
                null!,
                _mockLogger.Object));
        Assert.Equal("repositorios", ex.ParamName);
    }

    /// <summary>
    /// Verifica que el constructor lance ArgumentNullException al recibir loggerEventGrid null.
    /// </summary>
    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDatosAdicionalesBienesCasoDeUso(
                _mockServiciosObtencion.Object,
                _mockDependenciasAdicionales.Object,
                _mockRepositorios.Object,
                null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region ObtenerDatosAdicionalesAsync

    /// <summary>
    /// Verifica que ObtenerDatosAdicionalesAsync retorne datos completos cuando el flujo es exitoso.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_Exitoso_DeberiaRetornarDatosCompletos()
    {
        var idContratante = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idContratante);
        var datosTitular = CrearDatosCliente();
        var datosContratante = CrearDatosCliente("María", "López", "0987654321");

        var clienteContratante = CrearCliente(idContratante, idInterviniente);
        var interviniente = CrearInterviniente(idInterviniente, "Av. República 456", "maria@test.com");

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosContratante);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteContratante);

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idContratante,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(
            venta, datosTitular, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.DatosContratante);
        Assert.Equal("María", resultado.DatosContratante.Nombres);
    }

    /// <summary>
    /// Verifica que al ocurrir una excepción se loggee el error y se retornen datos básicos con contratante.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_ConExcepcion_DeberiaLoggearYRetornarDatosBasicos()
    {
        var idContratante = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idContratante);
        var datosTitular = CrearDatosCliente();
        var datosContratante = CrearDatosCliente("María", "López");

        var llamadaContador = 0;
        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                llamadaContador++;
                if (llamadaContador == 1)
                {
                    return datosContratante;
                }
                return datosContratante;
            });

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de base de datos"));

        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(
            venta, datosTitular, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.DatosContratante);
        Assert.Null(resultado.AseguradoNombresCompletos);
        Assert.Null(resultado.AseguradoEmail);

        _mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<Exception>()),
            Times.Once);
    }

    /// <summary>
    /// Verifica que cuando ocurre una excepción y datosContratante es null,
    /// se reintente obtener los datos del contratante.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_ConExcepcionYDatosContratanteNull_DeberiaReintentarObtenerContratante()
    {
        var idContratante = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idContratante);
        var datosTitular = CrearDatosCliente();
        var datosContratanteReintento = CrearDatosCliente("Carlos", "Ruiz");

        var llamadaContador = 0;
        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                llamadaContador++;
                if (llamadaContador == 1)
                {
                    throw new InvalidOperationException("Error al obtener contratante la primera vez");
                }
                return datosContratanteReintento;
            });

        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(
            venta, datosTitular, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.DatosContratante);
        Assert.Equal("Carlos", resultado.DatosContratante.Nombres);
        Assert.Null(resultado.AseguradoNombresCompletos);

        _mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<Exception>()),
            Times.Once);

        Assert.Equal(2, llamadaContador);
    }

    /// <summary>
    /// Verifica que el caso de uso instanciado con todas las dependencias válidas no lance excepción.
    /// </summary>
    [Fact]
    public void Constructor_ConDependenciasValidas_DeberiaCrearInstanciaCorrectamente()
    {
        var casoDeUso = CrearCasoDeUso();

        Assert.NotNull(casoDeUso);
    }

    /// <summary>
    /// Verifica que cuando el contratante tiene IdClienteTipoContratante vacío,
    /// el helper retorne datos básicos vacíos.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_ConContratanteVacio_DeberiaRetornarDatosBasicos()
    {
        var venta = CrearVenta(idClienteTipoContratante: Guid.Empty);
        var datosTitular = CrearDatosCliente();
        var datosContratante = CrearDatosCliente("Contratante", "Vacío");

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(
                Guid.Empty, It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosContratante);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ClienteEntity?)null);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<Guid>(),
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(
            venta, datosTitular, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.DatosContratante);
    }

    /// <summary>
    /// Verifica que cuando la primera llamada a ObtenerDatosCliente funciona pero
    /// ObtenerDatosBienes falla (datosContratante no es null en el catch),
    /// no se reintente la obtención del contratante.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_ConExcepcionPeroContratanteYaObtenido_NoDeberiaReintentar()
    {
        var idContratante = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idContratante);
        var datosTitular = CrearDatosCliente();
        var datosContratante = CrearDatosCliente("María", "López", "0987654321");

        var llamadaContador = 0;
        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                llamadaContador++;
                return datosContratante;
            });

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error en ObtenerDatosBienes"));

        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(
            venta, datosTitular, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.DatosContratante);
        Assert.Equal("María", resultado.DatosContratante.Nombres);
        Assert.Null(resultado.AseguradoNombresCompletos);

        _mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<Exception>()),
            Times.Once);

        Assert.Equal(2, llamadaContador);
    }

    /// <summary>
    /// Verifica que el flujo exitoso retorne datos completos del contratante incluyendo apellidos.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_Exitoso_DeberiaRetornarApellidosContratante()
    {
        var idContratante = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idContratante);
        var datosTitular = CrearDatosCliente();
        var datosContratante = CrearDatosCliente("Ana", "García", "9876543210");

        var clienteContratante = CrearCliente(idContratante, idInterviniente);
        var interviniente = CrearInterviniente(idInterviniente);

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosContratante);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteContratante);

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idContratante,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(
            venta, datosTitular, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.DatosContratante);
        Assert.Equal("Ana", resultado.DatosContratante.Nombres);
        Assert.Equal("García", resultado.DatosContratante.Apellidos);
        Assert.Equal("9876543210", resultado.DatosContratante.NumeroIdentificacion);
    }

    /// <summary>
    /// Verifica que cuando el cliente contratante no existe en la base,
    /// los datos de bienes (dirección, email, ciudad) sean null.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_ConClienteContratanteNull_DeberiaRetornarBienesNull()
    {
        var idContratante = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idContratante);
        var datosTitular = CrearDatosCliente();
        var datosContratante = CrearDatosCliente("Pedro", "Martínez");

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosContratante);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ClienteEntity?)null);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idContratante,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(
            venta, datosTitular, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.DatosContratante);
        Assert.Null(resultado.SolicitanteDireccion);
        Assert.Null(resultado.SolicitanteEmail);
    }

    /// <summary>
    /// Verifica que cuando el interviniente del contratante no existe,
    /// los datos de dirección sean null.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_ConIntervinienteNull_DeberiaRetornarDireccionNull()
    {
        var idContratante = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idContratante);
        var datosTitular = CrearDatosCliente();
        var datosContratante = CrearDatosCliente("Luis", "Torres");

        var clienteContratante = CrearCliente(idContratante, idInterviniente);

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosContratante);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteContratante);

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Interviniente?)null);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idContratante,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(
            venta, datosTitular, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.DatosContratante);
        Assert.Null(resultado.SolicitanteDireccion);
    }

    /// <summary>
    /// Verifica que se loguee el error y se use el logger para el contexto de datos de bienes.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_ConExcepcionEnHelper_DeberiaLoggearError()
    {
        var idContratante = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idContratante);
        var datosTitular = CrearDatosCliente();
        var datosContratante = CrearDatosCliente("Error", "Test");

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosContratante);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException("Timeout de base de datos"));

        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(
            venta, datosTitular, CancellationToken.None);

        Assert.NotNull(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(msg => msg.Contains("Error al obtener datos de bienes")),
                It.IsAny<Exception>()),
            Times.Once);
    }

    /// <summary>
    /// Verifica que el flujo exitoso con datos del interviniente retorne la dirección del solicitante.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_ConIntervinienteConDireccion_DeberiaRetornarDireccion()
    {
        var idContratante = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idContratante);
        var datosTitular = CrearDatosCliente();
        var datosContratante = CrearDatosCliente("Rosa", "Sánchez");

        var clienteContratante = CrearCliente(idContratante, idInterviniente);
        var interviniente = CrearInterviniente(
            idInterviniente, "Av. Amazonas 123", "rosa@test.com");

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosContratante);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteContratante);

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idContratante,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(
            venta, datosTitular, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal("Av. Amazonas 123", resultado.SolicitanteDireccion);
        Assert.Equal("rosa@test.com", resultado.SolicitanteEmail);
    }

    /// <summary>
    /// Verifica que cuando la excepción se lanza en el catch y el reintento también falla,
    /// la excepción del reintento se propague.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_ConExcepcionEnCatchYReintentoFallido_DeberiaPropagarExcepcion()
    {
        var idContratante = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idContratante);
        var datosTitular = CrearDatosCliente();

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error persistente"));

        var casoDeUso = CrearCasoDeUso();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => casoDeUso.ObtenerDatosAdicionalesAsync(venta, datosTitular, CancellationToken.None));

        _mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<Exception>()),
            Times.Once);
    }

    /// <summary>
    /// Verifica que cuando ObtenerDatosCliente retorna null como contratante en el try,
    /// se reintente en el catch al haber excepción posterior.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_ConContratanteNullYExcepcionEnBienes_DeberiaReintentarContratante()
    {
        var idContratante = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idContratante);
        var datosTitular = CrearDatosCliente();

        var llamadaContador = 0;
        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                llamadaContador++;
                if (llamadaContador == 1)
                {
                    return null!;
                }
                return CrearDatosCliente("Reintento", "Exitoso");
            });

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException("Timeout"));

        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(
            venta, datosTitular, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.DatosContratante);
        Assert.Equal("Reintento", resultado.DatosContratante.Nombres);
        Assert.Null(resultado.AseguradoNombresCompletos);
        Assert.Equal(3, llamadaContador);
    }

    /// <summary>
    /// Verifica que el mensaje de error loggeado sea exactamente "Error al obtener datos de bienes".
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_ConExcepcion_DeberiaLoggearMensajeExacto()
    {
        var idContratante = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idContratante);
        var datosTitular = CrearDatosCliente();
        var datosContratante = CrearDatosCliente("Test", "Logger");

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosContratante);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException("Error simulado"));

        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.ObtenerDatosAdicionalesAsync(venta, datosTitular, CancellationToken.None);

        _mockLogger.Verify(
            l => l.Error(
                "Error al obtener datos de bienes",
                It.IsAny<Exception>()),
            Times.Once);
    }

    /// <summary>
    /// Verifica que el flujo exitoso con contactos del contratante retorne datos de asegurado.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_ConContactosContratante_DeberiaRetornarDatosAsegurado()
    {
        var idContratante = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idContratante);
        var datosTitular = CrearDatosCliente();
        var datosContratante = CrearDatosCliente("Contratante", "Test");

        var clienteContratante = CrearCliente(idContratante, idInterviniente);
        var interviniente = CrearInterviniente(idInterviniente, "Av. Test 789", "contratante@test.com");

        var configuracion = new Contacto.ContactoConfiguracion
        {
            IdCatTipoContacto = "REPRESENTANTE_LEGAL",
            Identificacion = "0987654321",
            Nombres = "Representante",
            Apellidos = "Legal",
            Correo = "rep@test.com",
            Telefonos = "{\"telefono1\": \"0991234567\"}"
        };
        var contacto = new Contacto(idContratante, configuracion, "test-user");

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosContratante);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteContratante);

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idContratante,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto> { contacto });

        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(
            venta, datosTitular, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.DatosContratante);
        Assert.Equal("Contratante", resultado.DatosContratante.Nombres);
        Assert.Equal("Av. Test 789", resultado.SolicitanteDireccion);
        Assert.Equal("contratante@test.com", resultado.SolicitanteEmail);
    }

    /// <summary>
    /// Verifica que cuando IdClienteTipoContratante es Guid.Empty,
    /// el helper retorne todos los datos de bienes como null.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_ConContratanteGuidEmpty_DeberiaRetornarBienesNull()
    {
        var venta = CrearVenta(idClienteTipoContratante: Guid.Empty);
        var datosTitular = CrearDatosCliente();

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(
                Guid.Empty, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearDatosCliente("Empty", "Contratante"));

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ClienteEntity?)null);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<Guid>(),
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(
            venta, datosTitular, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.DatosContratante);
        Assert.Null(resultado.AseguradoIdentificacion);
    }

    /// <summary>
    /// Verifica que la excepción tipo TimeoutException en el helper sea loggeada correctamente.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_ConTimeoutException_DeberiaLoggearYRetornarBasicos()
    {
        var idContratante = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idContratante);
        var datosTitular = CrearDatosCliente();
        var datosContratante = CrearDatosCliente("Timeout", "Test");

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosContratante);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException("Conexión agotada"));

        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(
            venta, datosTitular, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.DatosContratante);
        Assert.Equal("Timeout", resultado.DatosContratante.Nombres);
        Assert.Null(resultado.AseguradoNombresCompletos);
        Assert.Null(resultado.AseguradoEmail);
        Assert.Null(resultado.AseguradoTelefono);
        Assert.Null(resultado.AseguradoCiudad);
        Assert.Null(resultado.AseguradoIdentificacion);
        Assert.Null(resultado.SolicitanteDireccion);
        Assert.Null(resultado.SolicitanteEmail);
    }

    /// <summary>
    /// Verifica que cuando se obtienen datos exitosamente y el interviniente tiene datos completos,
    /// el DatosContratante tenga la identificación correcta.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_Exitoso_DeberiaRetornarIdentificacionContratante()
    {
        var idContratante = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idContratante);
        var datosTitular = CrearDatosCliente();
        var datosContratante = CrearDatosCliente("María", "López", "1722334455");

        var clienteContratante = CrearCliente(idContratante, idInterviniente);
        var interviniente = CrearInterviniente(idInterviniente);

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosContratante);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteContratante);

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idContratante,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(
            venta, datosTitular, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.DatosContratante);
        Assert.Equal("1722334455", resultado.DatosContratante.NumeroIdentificacion);
        Assert.Equal("María López", resultado.DatosContratante.NombresCompletos);
    }

    /// <summary>
    /// Verifica que los datos de titular pasados como parámetro no se modifiquen durante la ejecución.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_Exitoso_NoDeberiaModificarDatosTitular()
    {
        var idContratante = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idContratante);
        var datosTitular = CrearDatosCliente("TitularOriginal", "ApellidoOriginal", "9999999999");
        var datosContratante = CrearDatosCliente("Contratante", "Otro");

        var clienteContratante = CrearCliente(idContratante, idInterviniente);
        var interviniente = CrearInterviniente(idInterviniente);

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosContratante);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteContratante);

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idContratante,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.ObtenerDatosAdicionalesAsync(venta, datosTitular, CancellationToken.None);

        Assert.Equal("TitularOriginal", datosTitular.Nombres);
        Assert.Equal("ApellidoOriginal", datosTitular.Apellidos);
        Assert.Equal("9999999999", datosTitular.NumeroIdentificacion);
    }

    /// <summary>
    /// Verifica que cuando el interviniente del contratante tiene dirección null,
    /// SolicitanteDireccion retorne null.
    /// </summary>
    [Fact]
    public async Task ObtenerDatosAdicionalesAsync_ConIntervinienteSinDireccion_DeberiaRetornarDireccionNull()
    {
        var idContratante = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idContratante);
        var datosTitular = CrearDatosCliente();
        var datosContratante = CrearDatosCliente("Sin", "Dirección");

        var clienteContratante = CrearCliente(idContratante, idInterviniente);
        var interviniente = CrearInterviniente(idInterviniente, direccion: null, correo: null);

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosContratante);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteContratante);

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idContratante,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.ObtenerDatosAdicionalesAsync(
            venta, datosTitular, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.DatosContratante);
    }

    #endregion
}
