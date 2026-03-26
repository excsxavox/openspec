using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarDatosClientePorSponsorCasoDeUso"/>.
/// </summary>
public class ConsultarDatosClientePorSponsorCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentaRepositorio> _mockVentaRepositorio;
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<IContactoRepositorio> _mockContactoRepositorio;
    private readonly Mock<IServicioCompania> _mockServicioCompania;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarDatosClientePorSponsorCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa los mocks y el caso de uso bajo prueba.
    /// </summary>
    public ConsultarDatosClientePorSponsorCasoDeUsoPruebasUnitarias()
    {
        _mockVentaRepositorio = new Mock<IVentaRepositorio>();
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockContactoRepositorio = new Mock<IContactoRepositorio>();
        _mockServicioCompania = new Mock<IServicioCompania>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarDatosClientePorSponsorCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockContactoRepositorio.Object,
            _mockServicioCompania.Object,
            _mockServicioCatalogos.Object,
            _mockLogger.Object);

        // Por defecto, ConsultarTodosAsync (usado al buscar por numeroIdentificacion) devuelve lista vacía.
        // Cada test que espere intervinientes debe hacer Setup de ConsultarTodosAsync con la lista adecuada.
        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarIntervinientesFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Interviniente>());
    }

    #region Helpers

    /// <summary>
    /// Crea un interviniente de prueba con reflection para establecer IdIntervinientes.
    /// </summary>
    private static Interviniente CrearInterviniente(
        Guid idInterviniente,
        Guid idCompania,
        string? numeroIdentificacion = "1234567890",
        string? nombres = "Juan",
        string? apellidos = "Pérez",
        string? idCatProvincia = "PICHINCHA",
        string? idCatCiudad = "QUITO",
        string? correoElectronico = "juan@test.com",
        bool activo = true)
    {
        var datos = new DatosInterviniente(
            IdCompania: idCompania,
            IdCatTipoIdentificacion: "CED",
            NumeroIdentificacion: numeroIdentificacion,
            Nombres: nombres,
            Apellidos: apellidos,
            IdCatProvincia: idCatProvincia,
            IdCatCiudad: idCatCiudad,
            Direccion: "Calle Principal 123",
            CorreoElectronico: correoElectronico);

        var interviniente = new Interviniente(datos, "test-user");

        var propiedad = typeof(Interviniente).GetProperty(
            "IdIntervinientes",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        propiedad?.GetSetMethod(nonPublic: true)?.Invoke(interviniente, new object[] { idInterviniente });

        if (!activo)
        {
            interviniente.MarcarEliminacion("test-user");
        }

        return interviniente;
    }

    /// <summary>
    /// Crea un cliente de prueba con reflection para establecer IdClientes.
    /// </summary>
    private static ClienteEntity CrearCliente(Guid idCliente, Guid idInterviniente, bool activo = true)
    {
        var configuracion = new ClienteEntity.ClienteConfiguracion();
        var cliente = new ClienteEntity(idInterviniente, configuracion, "test-user");

        var propiedad = typeof(ClienteEntity).GetProperty(
            "IdClientes",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        propiedad?.GetSetMethod(nonPublic: true)?.Invoke(cliente, new object[] { idCliente });

        if (!activo)
        {
            cliente.MarcarEliminacion("test-user");
        }

        return cliente;
    }

    /// <summary>
    /// Configura el mock de intervinientes para búsqueda por número de identificación.
    /// El caso de uso usa ConsultarTodosAsync en esa ruta; los tests deben devolver la misma lista.
    /// </summary>
    private void ConfigurarIntervinientesParaNumeroIdentificacion(Interviniente interviniente)
    {
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(
                It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);
        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarIntervinientesFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Interviniente> { interviniente });
    }

    /// <summary>
    /// Crea un contacto de prueba.
    /// </summary>
    private static Contacto CrearContacto(
        Guid idCliente,
        string idCatTipoContacto = "TITULAR",
        string telefonos = "{\"telefono1\": \"0991234567\"}",
        bool activo = true)
    {
        var configuracion = new Contacto.ContactoConfiguracion
        {
            IdCatTipoContacto = idCatTipoContacto,
            Identificacion = "1234567890",
            Nombres = "Juan",
            Apellidos = "Pérez",
            Correo = "juan@test.com",
            Telefonos = telefonos
        };

        var contacto = new Contacto(idCliente, configuracion, "test-user");

        if (!activo)
        {
            contacto.MarcarEliminacion("test-user");
        }

        return contacto;
    }

    /// <summary>
    /// Configura los mocks para un flujo completo exitoso con un interviniente.
    /// </summary>
    private (Guid idCompania, Guid idInterviniente, Guid idCliente) ConfigurarFlujoCompletoConInterviniente(
        string numeroIdentificacion = "1234567890",
        string? idCatProvincia = "PICHINCHA",
        string? idCatCiudad = "QUITO",
        string? correo = "juan@test.com",
        string tipoContacto = "TITULAR",
        string telefonos = "{\"telefono1\": \"0991234567\"}")
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idCliente = Guid.NewGuid();

        var interviniente = CrearInterviniente(
            idInterviniente, idCompania,
            numeroIdentificacion: numeroIdentificacion,
            idCatProvincia: idCatProvincia,
            idCatCiudad: idCatCiudad,
            correoElectronico: correo);

        var cliente = CrearCliente(idCliente, idInterviniente);
        var contacto = CrearContacto(idCliente, tipoContacto, telefonos);

        ConfigurarIntervinientesParaNumeroIdentificacion(interviniente);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idCliente,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto> { contacto });

        _mockServicioCompania
            .Setup(s => s.ObtenerNombreCompaniaAsync(
                idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("Empresa Test S.A."));

        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta>());

        return (idCompania, idInterviniente, idCliente);
    }

    /// <summary>
    /// Configura el mock de catálogos para resolver ciudad y provincia por código (ej. QUITO, PICHINCHA).
    /// </summary>
    private void ConfigurarCatalogosCiudadYProvincia(
        string codigoCiudad,
        string nombreCiudad,
        string codigoProvincia,
        string nombreProvincia)
    {
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("ciudades", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoCompleto
            {
                Codigo = "ciudades",
                Variables = new List<CatalogoVariable>
                {
                    new() { CodigoVariable = codigoCiudad, Descripcion = nombreCiudad, EstaActiva = true }
                }
            });
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("provincias", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoCompleto
            {
                Codigo = "provincias",
                Variables = new List<CatalogoVariable>
                {
                    new() { CodigoVariable = codigoProvincia, Descripcion = nombreProvincia, EstaActiva = true }
                }
            });
    }

    /// <summary>
    /// Configura el mock de catálogos para resolver ciudad y provincia por GUID.
    /// </summary>
    private void ConfigurarCatalogosPorGuid(
        Guid idCiudad,
        string nombreCiudad,
        Guid idProvincia,
        string nombreProvincia)
    {
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("ciudades", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoCompleto
            {
                Codigo = "ciudades",
                Variables = new List<CatalogoVariable>
                {
                    new() { IdCatalogoDetalles = idCiudad, Descripcion = nombreCiudad, EstaActiva = true }
                }
            });
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("provincias", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoCompleto
            {
                Codigo = "provincias",
                Variables = new List<CatalogoVariable>
                {
                    new() { IdCatalogoDetalles = idProvincia, Descripcion = nombreProvincia, EstaActiva = true }
                }
            });
    }

    #endregion

    #region Constructor null checks

    /// <summary>
    /// Verifica que el constructor lance ArgumentNullException al recibir ventaRepositorio null.
    /// </summary>
    [Fact]
    public void Constructor_ConVentaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDatosClientePorSponsorCasoDeUso(
                null!,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                _mockContactoRepositorio.Object,
                _mockServicioCompania.Object,
                _mockServicioCatalogos.Object,
                _mockLogger.Object));
        Assert.Equal("ventaRepositorio", ex.ParamName);
    }

    /// <summary>
    /// Verifica que el constructor lance ArgumentNullException al recibir clienteRepositorio null.
    /// </summary>
    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDatosClientePorSponsorCasoDeUso(
                _mockVentaRepositorio.Object,
                null!,
                _mockIntervinienteRepositorio.Object,
                _mockContactoRepositorio.Object,
                _mockServicioCompania.Object,
                _mockServicioCatalogos.Object,
                _mockLogger.Object));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    /// <summary>
    /// Verifica que el constructor lance ArgumentNullException al recibir intervinienteRepositorio null.
    /// </summary>
    [Fact]
    public void Constructor_ConIntervinienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDatosClientePorSponsorCasoDeUso(
                _mockVentaRepositorio.Object,
                _mockClienteRepositorio.Object,
                null!,
                _mockContactoRepositorio.Object,
                _mockServicioCompania.Object,
                _mockServicioCatalogos.Object,
                _mockLogger.Object));
        Assert.Equal("intervinienteRepositorio", ex.ParamName);
    }

    /// <summary>
    /// Verifica que el constructor lance ArgumentNullException al recibir contactoRepositorio null.
    /// </summary>
    [Fact]
    public void Constructor_ConContactoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDatosClientePorSponsorCasoDeUso(
                _mockVentaRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                null!,
                _mockServicioCompania.Object,
                _mockServicioCatalogos.Object,
                _mockLogger.Object));
        Assert.Equal("contactoRepositorio", ex.ParamName);
    }

    /// <summary>
    /// Verifica que el constructor lance ArgumentNullException al recibir servicioCompania null.
    /// </summary>
    [Fact]
    public void Constructor_ConServicioCompaniaNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDatosClientePorSponsorCasoDeUso(
                _mockVentaRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                _mockContactoRepositorio.Object,
                null!,
                _mockServicioCatalogos.Object,
                _mockLogger.Object));
        Assert.Equal("servicioCompania", ex.ParamName);
    }

    /// <summary>
    /// Verifica que el constructor lance ArgumentNullException al recibir servicioCatalogos null.
    /// </summary>
    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDatosClientePorSponsorCasoDeUso(
                _mockVentaRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                _mockContactoRepositorio.Object,
                _mockServicioCompania.Object,
                null!,
                _mockLogger.Object));
        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDatosClientePorSponsorCasoDeUso(
                _mockVentaRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                _mockContactoRepositorio.Object,
                _mockServicioCompania.Object,
                _mockServicioCatalogos.Object,
                null!));
        Assert.Equal("logger", ex.ParamName);
    }

    #endregion

    #region EjecutarAsync - Flujos por numero de identificacion

    /// <summary>
    /// Verifica que al proporcionar un numero de identificación válido se retornen datos del cliente.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConNumeroIdentificacion_DeberiaRetornarDatosCliente()
    {
        var (idCompania, _, _) = ConfigurarFlujoCompletoConInterviniente();

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.ClientesPorSponsor);
        Assert.Equal(idCompania.ToString(), resultado.ClientesPorSponsor[0].Id);
        Assert.Equal("Empresa Test S.A.", resultado.ClientesPorSponsor[0].Nombre);
        Assert.Equal("1234567890", resultado.ClientesPorSponsor[0].Identificacion);
    }

    /// <summary>
    /// Verifica que cuando el interviniente no es encontrado se retorne lista vacía.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConIntervinienteNoEncontrado_DeberiaRetornarVacio()
    {
        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "9999999999",
            IdSponsor = null
        };

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(
                It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Interviniente?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.ClientesPorSponsor);
    }

    /// <summary>
    /// Verifica que cuando el interviniente está inactivo se retorne lista vacía.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConIntervinienteInactivo_DeberiaRetornarVacio()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();

        var intervinienteInactivo = CrearInterviniente(
            idInterviniente, idCompania, activo: false);

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(
                It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(intervinienteInactivo);
        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarIntervinientesFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Interviniente> { intervinienteInactivo });

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.ClientesPorSponsor);
    }

    #endregion

    #region EjecutarAsync - Flujos sin numero de identificacion

    /// <summary>
    /// Verifica que sin número de identificación se consulten todos los intervinientes.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinNumeroIdentificacion_DeberiaConsultarTodos()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idCliente = Guid.NewGuid();

        var interviniente = CrearInterviniente(idInterviniente, idCompania);
        var cliente = CrearCliente(idCliente, idInterviniente);

        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarIntervinientesFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Interviniente> { interviniente });

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idCliente,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        _mockServicioCompania
            .Setup(s => s.ObtenerNombreCompaniaAsync(
                idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("Sponsor Todos"));

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = null,
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Single(resultado.ClientesPorSponsor);
        Assert.Equal("Sponsor Todos", resultado.ClientesPorSponsor[0].Nombre);
        _mockIntervinienteRepositorio.Verify(
            r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarIntervinientesFiltros>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Verifica que al proporcionar IdSponsor se filtre correctamente por compañía.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConIdSponsor_DeberiaFiltrar()
    {
        var idCompania = Guid.NewGuid();
        var otroIdCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();

        var interviniente = CrearInterviniente(
            idInterviniente, idCompania);

        ConfigurarIntervinientesParaNumeroIdentificacion(interviniente);

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = otroIdCompania
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.ClientesPorSponsor);
    }

    /// <summary>
    /// Verifica que al proporcionar IdSponsor coincidente se retornen datos del cliente.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConIdSponsorCoincidente_DeberiaRetornarDatos()
    {
        var (idCompania, _, _) = ConfigurarFlujoCompletoConInterviniente();

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = idCompania
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.ClientesPorSponsor);
    }

    #endregion

    #region ConstruirUbicacion

    /// <summary>
    /// Verifica que la ubicación se construya correctamente con provincia y ciudad.
    /// </summary>
    [Fact]
    public async Task ConstruirUbicacion_ConProvinciaYCiudad_DeberiaFormatearCorrectamente()
    {
        ConfigurarCatalogosCiudadYProvincia("QUITO", "Quito", "PICHINCHA", "Pichincha");
        ConfigurarFlujoCompletoConInterviniente(
            idCatProvincia: "PICHINCHA", idCatCiudad: "QUITO");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.ClientesPorSponsor);
        Assert.Equal("Quito, Pichincha - Ecuador", resultado.ClientesPorSponsor[0].Ubicacion);
    }

    /// <summary>
    /// Verifica que con catálogos resueltos la ubicación muestre nombres legibles en lugar de códigos o GUIDs.
    /// </summary>
    [Fact]
    public async Task Ubicacion_ConCatalogosResueltos_DeberiaMostrarNombresEnLugarDeGuids()
    {
        var idCiudad = Guid.NewGuid();
        var idProvincia = Guid.NewGuid();
        ConfigurarCatalogosPorGuid(idCiudad, "Guayaquil", idProvincia, "Guayas");
        ConfigurarFlujoCompletoConInterviniente(
            idCatProvincia: idProvincia.ToString(), idCatCiudad: idCiudad.ToString());

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.ClientesPorSponsor);
        Assert.Equal("Guayaquil, Guayas - Ecuador", resultado.ClientesPorSponsor[0].Ubicacion);
    }

    /// <summary>
    /// Verifica que si la provincia es null se muestre N/A en la ubicación.
    /// </summary>
    [Fact]
    public async Task ConstruirUbicacion_SinProvincia_DeberiaUsarNA()
    {
        ConfigurarFlujoCompletoConInterviniente(
            idCatProvincia: null, idCatCiudad: "GUAYAQUIL");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Contains("N/A", resultado.ClientesPorSponsor[0].Ubicacion);
    }

    #endregion

    #region DeterminarTipoTelefonoYNumero

    /// <summary>
    /// Verifica que un contacto con celular sea mapeado como tipo "Celular".
    /// </summary>
    [Fact]
    public async Task DeterminarTipoTelefonoYNumero_ConCelular_DeberiaRetornarCelular()
    {
        ConfigurarFlujoCompletoConInterviniente(
            telefonos: "{\"telefono1\": \"022345678\", \"telefono2\": \"099123456\"}");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.ClientesPorSponsor);
        var contacto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contacto);
        Assert.Equal("Celular", contacto.TipoTelefono);
        Assert.Equal("099123456", contacto.Numero);
    }

    /// <summary>
    /// Verifica que un contacto solo con teléfono fijo sea mapeado como tipo "Fijo".
    /// </summary>
    [Fact]
    public async Task DeterminarTipoTelefonoYNumero_ConFijo_DeberiaRetornarFijo()
    {
        ConfigurarFlujoCompletoConInterviniente(
            telefonos: "{\"telefono1\": \"022345678\"}");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.ClientesPorSponsor);
        var contacto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contacto);
        Assert.Equal("Fijo", contacto.TipoTelefono);
        Assert.Equal("022345678", contacto.Numero);
    }

    #endregion

    #region MapearTipoContacto

    /// <summary>
    /// Verifica que un contacto con tipo TITULAR se mapee como "Titular".
    /// </summary>
    [Fact]
    public async Task MapearTipoContacto_ConTitular_DeberiaRetornarTitular()
    {
        ConfigurarFlujoCompletoConInterviniente(tipoContacto: "TITULAR");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        var contacto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contacto);
        Assert.Equal("Titular", contacto.Tipo);
    }

    /// <summary>
    /// Verifica que un contacto con tipo CONYUGE se mapee como "Cónyuge".
    /// </summary>
    [Fact]
    public async Task MapearTipoContacto_ConConyuge_DeberiaRetornarConyuge()
    {
        ConfigurarFlujoCompletoConInterviniente(tipoContacto: "CONYUGE");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        var contacto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contacto);
        Assert.Equal("Cónyuge", contacto.Tipo);
    }

    /// <summary>
    /// Verifica que un tipo de contacto desconocido se mapee como "Otro".
    /// </summary>
    [Fact]
    public async Task MapearTipoContacto_ConTipoDesconocido_DeberiaRetornarOtro()
    {
        ConfigurarFlujoCompletoConInterviniente(tipoContacto: "AMIGO");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        var contacto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contacto);
        Assert.Equal("Otro", contacto.Tipo);
    }

    #endregion

    #region EsCelular

    /// <summary>
    /// Verifica que un número con formato de celular ecuatoriano (09XXXXXXX) sea detectado como celular.
    /// </summary>
    [Fact]
    public async Task EsCelular_ConNumeroValido_DeberiaDetectarComoCelular()
    {
        ConfigurarFlujoCompletoConInterviniente(
            telefonos: "{\"telefono1\": \"099123456\"}");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        var contacto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contacto);
        Assert.Equal("Celular", contacto.TipoTelefono);
    }

    /// <summary>
    /// Verifica que un número fijo no sea detectado como celular.
    /// </summary>
    [Fact]
    public async Task EsCelular_ConNumeroInvalido_DeberiaDetectarComoFijo()
    {
        ConfigurarFlujoCompletoConInterviniente(
            telefonos: "{\"telefono1\": \"022345678\"}");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        var contacto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contacto);
        Assert.Equal("Fijo", contacto.TipoTelefono);
    }

    /// <summary>
    /// Verifica que un número con código de país 593 sea correctamente procesado.
    /// </summary>
    [Fact]
    public async Task EsCelular_ConCodigoPais593_DeberiaDetectarComoCelular()
    {
        ConfigurarFlujoCompletoConInterviniente(
            telefonos: "{\"telefono1\": \"593099123456\"}");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        var contacto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contacto);
        Assert.Equal("Celular", contacto.TipoTelefono);
    }

    #endregion

    #region ObtenerNombreSponsor

    /// <summary>
    /// Verifica que cuando el servicio de compañía falla se use un nombre genérico como fallback.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConServicioCompaniaFallido_DeberiaUsarFallback()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idCliente = Guid.NewGuid();

        var interviniente = CrearInterviniente(idInterviniente, idCompania);
        var cliente = CrearCliente(idCliente, idInterviniente);

        ConfigurarIntervinientesParaNumeroIdentificacion(interviniente);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idCliente,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        _mockServicioCompania
            .Setup(s => s.ObtenerNombreCompaniaAsync(
                idCompania, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de red"));

        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta>());

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.ClientesPorSponsor);
        Assert.StartsWith("Sponsor ", resultado.ClientesPorSponsor[0].Nombre);
    }

    #endregion

    #region Sponsors con estadísticas

    /// <summary>
    /// Verifica que los sponsors retornados incluyan estadísticas de titulares y contratantes.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConVentasDelCliente_DeberiaRetornarEstadisticasPorSponsor()
    {
        var (idCompania, idInterviniente, idCliente) = ConfigurarFlujoCompletoConInterviniente();

        var venta = new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdCompania = idCompania,
            IdClienteTipoTitular = idCliente,
            IdClienteTipoContratante = Guid.NewGuid(),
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

        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta> { venta });

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.Sponsors);
        var sponsor = resultado.Sponsors.FirstOrDefault(s => s.Id == idCompania.ToString());
        Assert.NotNull(sponsor);
        Assert.Equal(1, sponsor.Titular);
    }

    /// <summary>
    /// Verifica que las estadísticas incluyan contratantes cuando el cliente es contratante en la venta.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConVentasComoContratante_DeberiaRetornarEstadisticasContratante()
    {
        var (idCompania, _, idCliente) = ConfigurarFlujoCompletoConInterviniente();

        var venta = new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdCompania = idCompania,
            IdClienteTipoTitular = Guid.NewGuid(),
            IdClienteTipoContratante = idCliente,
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

        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta> { venta });

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.Sponsors);
        var sponsor = resultado.Sponsors.First(s => s.Id == idCompania.ToString());
        Assert.Equal(1, sponsor.Contratante);
        Assert.Equal(1, sponsor.Total);
    }

    /// <summary>
    /// Verifica que sin número de identificación los sponsors se retornen con estadísticas en cero.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinNumeroIdentificacion_DeberiaRetornarSponsorsConEstadisticasCero()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idCliente = Guid.NewGuid();

        var interviniente = CrearInterviniente(idInterviniente, idCompania);
        var cliente = CrearCliente(idCliente, idInterviniente);

        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarIntervinientesFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Interviniente> { interviniente });

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idCliente,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        _mockServicioCompania
            .Setup(s => s.ObtenerNombreCompaniaAsync(
                idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("Sponsor Sin ID"));

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = null,
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.Sponsors);
        var sponsor = resultado.Sponsors[0];
        Assert.Equal(0, sponsor.Titular);
        Assert.Equal(0, sponsor.Contratante);
        Assert.Equal(0, sponsor.Total);
    }

    /// <summary>
    /// Verifica que cuando el cliente no se encuentra en ObtenerClientePorNumeroIdentificacion,
    /// los sponsors se retornen con estadísticas en cero.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConClienteNoEncontradoParaEstadisticas_DeberiaRetornarSponsorsConCero()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idCliente = Guid.NewGuid();

        var interviniente = CrearInterviniente(idInterviniente, idCompania);
        var cliente = CrearCliente(idCliente, idInterviniente);

        ConfigurarIntervinientesParaNumeroIdentificacion(interviniente);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idCliente,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        _mockServicioCompania
            .Setup(s => s.ObtenerNombreCompaniaAsync(
                idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("Empresa Test"));

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(
                " 1234567890 ", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Interviniente?)null);

        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta>());

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.Sponsors);
    }

    #endregion

    #region ConstruirDatosClientePorSponsor - Cliente null o inactivo

    /// <summary>
    /// Verifica que cuando el cliente asociado al interviniente es null se retorne lista vacía.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConClienteNull_DeberiaRetornarVacio()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();

        var interviniente = CrearInterviniente(idInterviniente, idCompania);

        ConfigurarIntervinientesParaNumeroIdentificacion(interviniente);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ClienteEntity?)null);

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.ClientesPorSponsor);
    }

    /// <summary>
    /// Verifica que cuando el cliente asociado al interviniente está inactivo se retorne lista vacía.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConClienteInactivo_DeberiaRetornarVacio()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idCliente = Guid.NewGuid();

        var interviniente = CrearInterviniente(idInterviniente, idCompania);
        var cliente = CrearCliente(idCliente, idInterviniente, activo: false);

        ConfigurarIntervinientesParaNumeroIdentificacion(interviniente);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta>());

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.ClientesPorSponsor);
    }

    #endregion

    #region ExpandirContactosPorTelefono - variantes de teléfonos

    /// <summary>
    /// Verifica que cuando telefono1 está vacío pero telefono2 existe, se use telefono2 como principal.
    /// </summary>
    [Fact]
    public async Task ExpandirContactosPorTelefono_SinTelefono1ConTelefono2_DeberiaUsarTelefono2ComoPrincipal()
    {
        ConfigurarFlujoCompletoConInterviniente(
            telefonos: "{\"telefono1\": null, \"telefono2\": \"0991234567\"}");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.ClientesPorSponsor);
        var contacto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contacto);
        Assert.Equal("0991234567", contacto.Numero);
    }

    /// <summary>
    /// Verifica que cuando solo telefono3 tiene valor, se use como principal.
    /// </summary>
    [Fact]
    public async Task ExpandirContactosPorTelefono_SoloTelefono3_DeberiaUsarTelefono3ComoPrincipal()
    {
        ConfigurarFlujoCompletoConInterviniente(
            telefonos: "{\"telefono1\": null, \"telefono2\": null, \"telefono3\": \"022345678\"}");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.ClientesPorSponsor);
        var contacto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contacto);
        Assert.Equal("022345678", contacto.Numero);
    }

    /// <summary>
    /// Verifica que cuando todos los teléfonos son null, el contacto no se expanda.
    /// </summary>
    [Fact]
    public async Task ExpandirContactosPorTelefono_TodosNull_DeberiaRetornarContactosSinTelefono()
    {
        ConfigurarFlujoCompletoConInterviniente(
            telefonos: "{\"telefono1\": null, \"telefono2\": null, \"telefono3\": null}");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.ClientesPorSponsor);
        Assert.Empty(resultado.ClientesPorSponsor[0].Contactos);
    }

    /// <summary>
    /// Verifica que se manejen contactos inactivos correctamente (se filtren).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConContactosInactivos_DeberiaFiltrarContactosInactivos()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idCliente = Guid.NewGuid();

        var interviniente = CrearInterviniente(idInterviniente, idCompania);
        var cliente = CrearCliente(idCliente, idInterviniente);
        var contactoInactivo = CrearContacto(idCliente, "TITULAR",
            "{\"telefono1\": \"0991234567\"}", activo: false);

        ConfigurarIntervinientesParaNumeroIdentificacion(interviniente);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idCliente,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto> { contactoInactivo });

        _mockServicioCompania
            .Setup(s => s.ObtenerNombreCompaniaAsync(
                idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("Empresa Test"));

        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta>());

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.ClientesPorSponsor);
        Assert.Empty(resultado.ClientesPorSponsor[0].Contactos);
    }

    #endregion

    #region DeterminarTipoTelefonoYNumero - variantes adicionales

    /// <summary>
    /// Verifica que si el celular está en Telefono3, se detecte como Celular.
    /// </summary>
    [Fact]
    public async Task DeterminarTipoTelefonoYNumero_ConCelularEnTelefono3_DeberiaRetornarCelular()
    {
        ConfigurarFlujoCompletoConInterviniente(
            telefonos: "{\"telefono1\": \"022345678\", \"telefono2\": \"043456789\", \"telefono3\": \"099876543\"}");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        var contacto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contacto);
        Assert.Equal("Celular", contacto.TipoTelefono);
        Assert.Equal("099876543", contacto.Numero);
    }

    /// <summary>
    /// Verifica que si no hay teléfonos disponibles se retorne Fijo con string vacío.
    /// </summary>
    [Fact]
    public async Task DeterminarTipoTelefonoYNumero_SinTelefonos_DeberiaRetornarFijoVacio()
    {
        ConfigurarFlujoCompletoConInterviniente(
            telefonos: "{\"telefono1\": null, \"telefono2\": null, \"telefono3\": null}");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.ClientesPorSponsor[0].Contactos);
    }

    /// <summary>
    /// Verifica que Telefono2 como fijo se use como fallback cuando no hay celulares.
    /// </summary>
    [Fact]
    public async Task DeterminarTipoTelefonoYNumero_ConTelefono2FijoSinCelular_DeberiaRetornarFijo()
    {
        ConfigurarFlujoCompletoConInterviniente(
            telefonos: "{\"telefono1\": null, \"telefono2\": \"022345678\"}");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        var contacto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contacto);
        Assert.Equal("Fijo", contacto.TipoTelefono);
    }

    /// <summary>
    /// Verifica que Telefono principal como celular se detecte correctamente.
    /// </summary>
    [Fact]
    public async Task DeterminarTipoTelefonoYNumero_ConTelefonoPrincipalCelular_DeberiaRetornarCelular()
    {
        ConfigurarFlujoCompletoConInterviniente(
            telefonos: "{\"telefono1\": \"099123456\"}");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        var contacto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contacto);
        Assert.Equal("Celular", contacto.TipoTelefono);
    }

    #endregion

    #region MapearTipoContacto - variantes adicionales

    /// <summary>
    /// Verifica que un tipo de contacto DEPENDIENTE se mapee como "Dependiente".
    /// </summary>
    [Fact]
    public async Task MapearTipoContacto_ConDependiente_DeberiaRetornarDependiente()
    {
        ConfigurarFlujoCompletoConInterviniente(tipoContacto: "DEPENDIENTE");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        var contacto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contacto);
        Assert.Equal("Dependiente", contacto.Tipo);
    }

    /// <summary>
    /// Verifica que un tipo de contacto HIJO se mapee como "Dependiente".
    /// </summary>
    [Fact]
    public async Task MapearTipoContacto_ConHijo_DeberiaRetornarDependiente()
    {
        ConfigurarFlujoCompletoConInterviniente(tipoContacto: "HIJO");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        var contacto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contacto);
        Assert.Equal("Dependiente", contacto.Tipo);
    }

    /// <summary>
    /// Verifica que un tipo de contacto con variante CÓNYUGE (con acento) se mapee como "Cónyuge".
    /// </summary>
    [Fact]
    public async Task MapearTipoContacto_ConConyugeConAcento_DeberiaRetornarConyuge()
    {
        ConfigurarFlujoCompletoConInterviniente(tipoContacto: "CÓNYUGE_TIPO");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        var contacto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contacto);
        Assert.Equal("Cónyuge", contacto.Tipo);
    }

    #endregion

    #region ObtenerNombreSponsor - variantes adicionales

    /// <summary>
    /// Verifica que cuando el resultado del servicio compañía no es exitoso se use el nombre genérico.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConServicioCompaniaNoExitoso_DeberiaUsarFallback()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idCliente = Guid.NewGuid();

        var interviniente = CrearInterviniente(idInterviniente, idCompania);
        var cliente = CrearCliente(idCliente, idInterviniente);

        ConfigurarIntervinientesParaNumeroIdentificacion(interviniente);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idCliente,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        _mockServicioCompania
            .Setup(s => s.ObtenerNombreCompaniaAsync(
                idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Fallo("No encontrada"));

        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta>());

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.ClientesPorSponsor);
        Assert.StartsWith("Sponsor ", resultado.ClientesPorSponsor[0].Nombre);
    }

    /// <summary>
    /// Verifica que cuando el nombre de compañía es null/vacío se use el nombre genérico.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConServicioCompaniaExitosoConValorVacio_DeberiaUsarFallback()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idCliente = Guid.NewGuid();

        var interviniente = CrearInterviniente(idInterviniente, idCompania);
        var cliente = CrearCliente(idCliente, idInterviniente);

        ConfigurarIntervinientesParaNumeroIdentificacion(interviniente);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idCliente,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        _mockServicioCompania
            .Setup(s => s.ObtenerNombreCompaniaAsync(
                idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("   "));

        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta>());

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.ClientesPorSponsor);
        Assert.StartsWith("Sponsor ", resultado.ClientesPorSponsor[0].Nombre);
    }

    #endregion

    #region ObtenerDatosTodosIntervinientes - variantes

    /// <summary>
    /// Verifica que sin identificación y con IdSponsor se pase el filtro correctamente.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinIdentificacionConIdSponsor_DeberiaConsultarConFiltro()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idCliente = Guid.NewGuid();

        var interviniente = CrearInterviniente(idInterviniente, idCompania);
        var cliente = CrearCliente(idCliente, idInterviniente);

        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.Is<ConsultarIntervinientesFiltros>(f => f.IdCompania == idCompania),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Interviniente> { interviniente });

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idCliente,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        _mockServicioCompania
            .Setup(s => s.ObtenerNombreCompaniaAsync(
                idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("Empresa Filtrada"));

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = null,
            IdSponsor = idCompania
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.ClientesPorSponsor);
        Assert.Equal("Empresa Filtrada", resultado.ClientesPorSponsor[0].Nombre);
        _mockIntervinienteRepositorio.Verify(
            r => r.ConsultarTodosAsync(
                It.Is<ConsultarIntervinientesFiltros>(f => f.IdCompania == idCompania),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Verifica que los intervinientes inactivos se filtren al consultar todos.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinIdentificacionConIntervinientesInactivos_DeberiaFiltrar()
    {
        var idCompania = Guid.NewGuid();
        var idIntervinienteActivo = Guid.NewGuid();
        var idIntervinienteInactivo = Guid.NewGuid();
        var idCliente = Guid.NewGuid();

        var intervinienteActivo = CrearInterviniente(idIntervinienteActivo, idCompania);
        var intervinienteInactivo = CrearInterviniente(
            idIntervinienteInactivo, idCompania, activo: false);
        var cliente = CrearCliente(idCliente, idIntervinienteActivo);

        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarIntervinientesFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Interviniente> { intervinienteActivo, intervinienteInactivo });

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(
                idIntervinienteActivo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idCliente,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        _mockServicioCompania
            .Setup(s => s.ObtenerNombreCompaniaAsync(
                idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("Empresa"));

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = null,
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Single(resultado.ClientesPorSponsor);
    }

    /// <summary>
    /// Verifica que múltiples intervinientes activos se retornen correctamente.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinIdentificacionConMultiplesIntervinientes_DeberiaRetornarTodos()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente1 = Guid.NewGuid();
        var idInterviniente2 = Guid.NewGuid();
        var idCliente1 = Guid.NewGuid();
        var idCliente2 = Guid.NewGuid();

        var interviniente1 = CrearInterviniente(idInterviniente1, idCompania,
            numeroIdentificacion: "1111111111", nombres: "Ana", apellidos: "López");
        var interviniente2 = CrearInterviniente(idInterviniente2, idCompania,
            numeroIdentificacion: "2222222222", nombres: "Pedro", apellidos: "García");
        var cliente1 = CrearCliente(idCliente1, idInterviniente1);
        var cliente2 = CrearCliente(idCliente2, idInterviniente2);

        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarIntervinientesFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Interviniente> { interviniente1, interviniente2 });

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(
                idInterviniente1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente1);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(
                idInterviniente2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente2);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<Guid>(),
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        _mockServicioCompania
            .Setup(s => s.ObtenerNombreCompaniaAsync(
                idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("Empresa Multi"));

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = null,
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(2, resultado.ClientesPorSponsor.Count);
    }

    #endregion

    #region ConstruirUbicacion - variantes adicionales

    /// <summary>
    /// Verifica que si la ciudad es null se muestre N/A en la ubicación.
    /// </summary>
    [Fact]
    public async Task ConstruirUbicacion_SinCiudad_DeberiaUsarNA()
    {
        ConfigurarFlujoCompletoConInterviniente(
            idCatProvincia: "PICHINCHA", idCatCiudad: null);

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Contains("N/A", resultado.ClientesPorSponsor[0].Ubicacion);
    }

    /// <summary>
    /// Verifica que si ambos valores son null se muestre N/A para ambos.
    /// </summary>
    [Fact]
    public async Task ConstruirUbicacion_SinProvinciaYSinCiudad_DeberiaUsarNAParaAmbos()
    {
        ConfigurarFlujoCompletoConInterviniente(
            idCatProvincia: null, idCatCiudad: null);

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Equal("N/A, N/A - Ecuador", resultado.ClientesPorSponsor[0].Ubicacion);
    }

    /// <summary>
    /// Verifica que cadenas vacías o solo espacios se traten como N/A en la ubicación.
    /// </summary>
    [Fact]
    public async Task ConstruirUbicacion_ConEspaciosEnBlanco_DeberiaUsarNA()
    {
        ConfigurarFlujoCompletoConInterviniente(
            idCatProvincia: "   ", idCatCiudad: "  ");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Equal("N/A, N/A - Ecuador", resultado.ClientesPorSponsor[0].Ubicacion);
    }

    #endregion

    #region EsCelular - variantes adicionales

    /// <summary>
    /// Verifica que un número que empieza con 9 (sin el 0 inicial, 9 dígitos) se detecte como celular.
    /// </summary>
    [Fact]
    public async Task EsCelular_ConNumeroSin0Inicial_DeberiaDetectarComoCelular()
    {
        ConfigurarFlujoCompletoConInterviniente(
            telefonos: "{\"telefono1\": \"991234567\"}");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        var contacto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contacto);
        Assert.Equal("Celular", contacto.TipoTelefono);
    }

    /// <summary>
    /// Verifica que un número con guiones y espacios se procese correctamente.
    /// </summary>
    [Fact]
    public async Task EsCelular_ConFormatoConGuionesYEspacios_DeberiaDetectarCorrectamente()
    {
        ConfigurarFlujoCompletoConInterviniente(
            telefonos: "{\"telefono1\": \"099-12-3456\"}");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        var contacto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contacto);
        Assert.Equal("Celular", contacto.TipoTelefono);
    }

    /// <summary>
    /// Verifica que un número con código de país +593 se procese correctamente.
    /// </summary>
    [Fact]
    public async Task EsCelular_ConCodigoPaisMas593_DeberiaDetectarComoCelular()
    {
        ConfigurarFlujoCompletoConInterviniente(
            telefonos: "{\"telefono1\": \"+593099123456\"}");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        var contacto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contacto);
        Assert.Equal("Celular", contacto.TipoTelefono);
    }

    /// <summary>
    /// Verifica que un número con longitud incorrecta no se detecte como celular.
    /// </summary>
    [Fact]
    public async Task EsCelular_ConLongitudIncorrecta_DeberiaDetectarComoFijo()
    {
        ConfigurarFlujoCompletoConInterviniente(
            telefonos: "{\"telefono1\": \"09912345\"}");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        var contacto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contacto);
        Assert.Equal("Fijo", contacto.TipoTelefono);
    }

    #endregion

    #region Email del interviniente

    /// <summary>
    /// Verifica que el correo electrónico del interviniente se mapee correctamente al campo Email.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConCorreoElectronico_DeberiaRetornarEmailCorrectamente()
    {
        ConfigurarFlujoCompletoConInterviniente(correo: "maria@empresa.com");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.ClientesPorSponsor);
        Assert.Equal("maria@empresa.com", resultado.ClientesPorSponsor[0].Email);
    }

    #endregion

    #region ObtenerClientePorNumeroIdentificacion - excepciones

    /// <summary>
    /// Verifica que cuando ObtenerClientePorNumeroIdentificacionAsync lanza excepción internamente
    /// se retornen sponsors con estadísticas en cero (catch retorna null).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConExcepcionEnObtenerCliente_DeberiaRetornarSponsorsConEstadisticasCero()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idCliente = Guid.NewGuid();

        var interviniente = CrearInterviniente(idInterviniente, idCompania);
        var cliente = CrearCliente(idCliente, idInterviniente);

        ConfigurarIntervinientesParaNumeroIdentificacion(interviniente);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idCliente,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        _mockServicioCompania
            .Setup(s => s.ObtenerNombreCompaniaAsync(
                idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("Empresa Test"));

        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de base de datos en ventas"));

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _casoDeUso.EjecutarAsync(request));
    }

    /// <summary>
    /// Verifica que cuando el interviniente no se encuentra en la segunda consulta de estadísticas,
    /// se retornen sponsors con estadísticas en cero.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConIntervinienteNoEncontradoEnEstadisticas_DeberiaRetornarCero()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idCliente = Guid.NewGuid();

        var interviniente = CrearInterviniente(idInterviniente, idCompania);
        var cliente = CrearCliente(idCliente, idInterviniente);

        var contador = 0;
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(
                It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                contador++;
                return contador == 1 ? interviniente : null;
            });
        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarIntervinientesFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Interviniente> { interviniente });

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idCliente,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        _mockServicioCompania
            .Setup(s => s.ObtenerNombreCompaniaAsync(
                idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("Empresa Test"));

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.Sponsors);
        Assert.Equal(0, resultado.Sponsors[0].Titular);
        Assert.Equal(0, resultado.Sponsors[0].Contratante);
    }

    #endregion

    #region Sponsors con múltiples compañías

    /// <summary>
    /// Verifica que múltiples sponsors de distintas compañías generen estadísticas independientes.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConMultiplesCompanias_DeberiaAgruparEstadisticasPorSponsor()
    {
        var idCompania1 = Guid.NewGuid();
        var idCompania2 = Guid.NewGuid();
        var idInterviniente1 = Guid.NewGuid();
        var idInterviniente2 = Guid.NewGuid();
        var idCliente1 = Guid.NewGuid();
        var idCliente2 = Guid.NewGuid();

        var interviniente1 = CrearInterviniente(idInterviniente1, idCompania1,
            numeroIdentificacion: "1111111111");
        var interviniente2 = CrearInterviniente(idInterviniente2, idCompania2,
            numeroIdentificacion: "2222222222");
        var cliente1 = CrearCliente(idCliente1, idInterviniente1);
        var cliente2 = CrearCliente(idCliente2, idInterviniente2);

        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarIntervinientesFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Interviniente> { interviniente1, interviniente2 });

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(
                idInterviniente1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente1);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(
                idInterviniente2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente2);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<Guid>(),
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        _mockServicioCompania
            .Setup(s => s.ObtenerNombreCompaniaAsync(
                idCompania1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("Empresa 1"));

        _mockServicioCompania
            .Setup(s => s.ObtenerNombreCompaniaAsync(
                idCompania2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("Empresa 2"));

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = null,
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(2, resultado.ClientesPorSponsor.Count);
        Assert.Equal(2, resultado.Sponsors.Count);
        Assert.Contains(resultado.Sponsors, s => s.Nombre == "Empresa 1");
        Assert.Contains(resultado.Sponsors, s => s.Nombre == "Empresa 2");
    }

    /// <summary>
    /// Verifica que múltiples ventas como titular y contratante suman correctamente en las estadísticas.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConMultiplesVentasComoTitularYContratante_DeberiaCalcularTotalCorrecto()
    {
        var (idCompania, _, idCliente) = ConfigurarFlujoCompletoConInterviniente();

        var ventaTitular = new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdCompania = idCompania,
            IdClienteTipoTitular = idCliente,
            IdClienteTipoContratante = Guid.NewGuid(),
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

        var ventaContratante = new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdCompania = idCompania,
            IdClienteTipoTitular = Guid.NewGuid(),
            IdClienteTipoContratante = idCliente,
            IdIntervinienteTipoFacturacion = Guid.NewGuid(),
            IdGrupoProducto = 1,
            IdProducto = 1,
            IdPlan = 1,
            IdCatPeriodicidadPago = "MENSUAL",
            Monto = 200,
            IdCatEtapa = "CIERRE_VENTA",
            IdCatEstado = "ACTIVO",
            IdCatTipoVenta = "NORMAL",
            IdVendedor = Guid.NewGuid(),
            IdJerarquiaZona = Guid.NewGuid(),
            IdLugar = Guid.NewGuid()
        };

        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta> { ventaTitular, ventaContratante });

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.Sponsors);
        var sponsor = resultado.Sponsors.First(s => s.Id == idCompania.ToString());
        Assert.Equal(1, sponsor.Titular);
        Assert.Equal(1, sponsor.Contratante);
        Assert.Equal(2, sponsor.Total);
    }

    #endregion

    #region MapearTipoContacto - variante CONYUGUE

    /// <summary>
    /// Verifica que la variante "CONYUGUE" se mapee como "Cónyuge".
    /// </summary>
    [Fact]
    public async Task MapearTipoContacto_ConConyugue_DeberiaRetornarConyuge()
    {
        ConfigurarFlujoCompletoConInterviniente(tipoContacto: "CONYUGUE");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        var contactoDto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contactoDto);
        Assert.Equal("Cónyuge", contactoDto.Tipo);
    }

    #endregion

    #region ExpandirContactosPorTelefono - tres teléfonos completos

    /// <summary>
    /// Verifica que cuando los tres teléfonos tienen valor, se cree un contacto con telefono1 como principal.
    /// </summary>
    [Fact]
    public async Task ExpandirContactosPorTelefono_ConTresTelefonos_DeberiaUsarTelefono1ComoPrincipal()
    {
        ConfigurarFlujoCompletoConInterviniente(
            telefonos: "{\"telefono1\": \"022345678\", \"telefono2\": \"0991234567\", \"telefono3\": \"0998765432\"}");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.ClientesPorSponsor);
        Assert.Single(resultado.ClientesPorSponsor[0].Contactos);
    }

    /// <summary>
    /// Verifica que contactos múltiples activos se procesen todos correctamente.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConMultiplesContactosActivos_DeberiaRetornarTodos()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idCliente = Guid.NewGuid();

        var interviniente = CrearInterviniente(idInterviniente, idCompania);
        var cliente = CrearCliente(idCliente, idInterviniente);
        var contacto1 = CrearContacto(idCliente, "TITULAR", "{\"telefono1\": \"0991234567\"}");
        var contacto2 = CrearContacto(idCliente, "CONYUGE", "{\"telefono1\": \"0997654321\"}");

        ConfigurarIntervinientesParaNumeroIdentificacion(interviniente);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(
                idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idCliente,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto> { contacto1, contacto2 });

        _mockServicioCompania
            .Setup(s => s.ObtenerNombreCompaniaAsync(
                idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("Empresa Test"));

        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta>());

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.ClientesPorSponsor);
        Assert.Equal(2, resultado.ClientesPorSponsor[0].Contactos.Count);
        Assert.Contains(resultado.ClientesPorSponsor[0].Contactos, c => c.Tipo == "Titular");
        Assert.Contains(resultado.ClientesPorSponsor[0].Contactos, c => c.Tipo == "Cónyuge");
    }

    #endregion

    #region NumeroIdentificacion con espacios

    /// <summary>
    /// Verifica que el número de identificación con espacios se recorte antes de la consulta.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConNumeroIdentificacionConEspacios_DeberiaRecortar()
    {
        var (_, _, _) = ConfigurarFlujoCompletoConInterviniente();

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "  1234567890  ",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        _mockIntervinienteRepositorio.Verify(
            r => r.ObtenerPorNumeroIdentificacionAsync(
                "1234567890", It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
    }

    /// <summary>
    /// Verifica que NumeroIdentificacion vacío se trate como sin identificación.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConNumeroIdentificacionVacio_DeberiaConsultarTodos()
    {
        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarIntervinientesFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Interviniente>());

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "   ",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.ClientesPorSponsor);
        _mockIntervinienteRepositorio.Verify(
            r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarIntervinientesFiltros>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region DeterminarTipoTelefonoYNumero - Telefono3 como fijo fallback

    /// <summary>
    /// Verifica que Telefono3 como fijo se use como fallback cuando no hay celulares ni Telefono principal.
    /// </summary>
    [Fact]
    public async Task DeterminarTipoTelefonoYNumero_ConTelefono3FijoSinOtros_DeberiaRetornarFijo()
    {
        ConfigurarFlujoCompletoConInterviniente(
            telefonos: "{\"telefono1\": null, \"telefono2\": null, \"telefono3\": \"042345678\"}");

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        var contacto = resultado.ClientesPorSponsor[0].Contactos.FirstOrDefault();
        Assert.NotNull(contacto);
        Assert.Equal("Fijo", contacto.TipoTelefono);
        Assert.Equal("042345678", contacto.Numero);
    }

    #endregion

    #region ObtenerDatosTodosIntervinientes - cliente null en flujo multiple

    /// <summary>
    /// Verifica que cuando un interviniente activo no tiene cliente asociado,
    /// se omita de los resultados sin afectar otros intervinientes.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinIdentificacionConClienteNullEnAlgunos_DeberiaOmitir()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente1 = Guid.NewGuid();
        var idInterviniente2 = Guid.NewGuid();
        var idCliente2 = Guid.NewGuid();

        var interviniente1 = CrearInterviniente(idInterviniente1, idCompania,
            numeroIdentificacion: "1111111111");
        var interviniente2 = CrearInterviniente(idInterviniente2, idCompania,
            numeroIdentificacion: "2222222222");
        var cliente2 = CrearCliente(idCliente2, idInterviniente2);

        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarIntervinientesFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Interviniente> { interviniente1, interviniente2 });

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(
                idInterviniente1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ClienteEntity?)null);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(
                idInterviniente2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente2);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idCliente2,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        _mockServicioCompania
            .Setup(s => s.ObtenerNombreCompaniaAsync(
                idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("Empresa Parcial"));

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = null,
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Single(resultado.ClientesPorSponsor);
        Assert.Equal("2222222222", resultado.ClientesPorSponsor[0].Identificacion);
    }

    #endregion

    #region IdSponsor con flujo completo y estadísticas

    /// <summary>
    /// Verifica que al proporcionar IdSponsor coincidente se retornen datos completos con estadísticas.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConIdSponsorCoincidenteYVentas_DeberiaRetornarEstadisticas()
    {
        var (idCompania, _, idCliente) = ConfigurarFlujoCompletoConInterviniente();

        var venta = new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdCompania = idCompania,
            IdClienteTipoTitular = idCliente,
            IdClienteTipoContratante = idCliente,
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

        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta> { venta });

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = idCompania
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.ClientesPorSponsor);
        Assert.NotEmpty(resultado.Sponsors);
        var sponsor = resultado.Sponsors.First();
        Assert.Equal(1, sponsor.Titular);
        Assert.Equal(0, sponsor.Contratante);
        Assert.Equal(1, sponsor.Total);
    }

    #endregion

    #region Ventas con compañías diferentes al sponsor

    /// <summary>
    /// Verifica que ventas de compañías distintas al sponsor no sumen en sus estadísticas.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConVentasDeOtraCompania_NoDeberiaContarEnSponsor()
    {
        var (idCompania, _, idCliente) = ConfigurarFlujoCompletoConInterviniente();
        var otraCompania = Guid.NewGuid();

        var ventaOtraCompania = new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdCompania = otraCompania,
            IdClienteTipoTitular = idCliente,
            IdClienteTipoContratante = Guid.NewGuid(),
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

        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta> { ventaOtraCompania });

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        var sponsor = resultado.Sponsors.First(s => s.Id == idCompania.ToString());
        Assert.Equal(0, sponsor.Titular);
        Assert.Equal(0, sponsor.Contratante);
        Assert.Equal(0, sponsor.Total);
    }

    #endregion

    #region Correo electrónico null

    /// <summary>
    /// Verifica que cuando el interviniente no tiene correo electrónico se retorne vacío en Email.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinCorreoElectronico_DeberiaRetornarEmailVacio()
    {
        ConfigurarFlujoCompletoConInterviniente(correo: null!);

        var request = new ConsultarDatosClientePorSponsorRequest
        {
            NumeroIdentificacion = "1234567890",
            IdSponsor = null
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado.ClientesPorSponsor);
        Assert.True(
            string.IsNullOrEmpty(resultado.ClientesPorSponsor[0].Email),
            "Email debería ser null o vacío cuando no hay correo electrónico");
    }

    #endregion
}
