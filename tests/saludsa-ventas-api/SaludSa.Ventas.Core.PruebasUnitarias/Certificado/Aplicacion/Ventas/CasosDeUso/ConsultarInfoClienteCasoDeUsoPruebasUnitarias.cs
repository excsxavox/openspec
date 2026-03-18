using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Dependencias;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using ClienteEntidad = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarInfoClienteCasoDeUso.
/// </summary>
public class ConsultarInfoClienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IContactoRepositorio> _mockContactoRepositorio;
    private readonly Mock<IClienteDireccionRepositorio> _mockClienteDireccionRepositorio;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<IObtenerIdCompaniaUsuarioPort> _mockObtenerIdCompaniaUsuario;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IVentaRepositorio> _mockVentaRepositorio;

    public ConsultarInfoClienteCasoDeUsoPruebasUnitarias()
    {
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockContactoRepositorio = new Mock<IContactoRepositorio>();
        _mockClienteDireccionRepositorio = new Mock<IClienteDireccionRepositorio>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockObtenerIdCompaniaUsuario = new Mock<IObtenerIdCompaniaUsuarioPort>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockVentaRepositorio = new Mock<IVentaRepositorio>();
    }

    private static RepositoriosInfoCliente CrearRepositorios(
        IIntervinienteRepositorio interviniente,
        IClienteRepositorio cliente,
        IContactoRepositorio contacto,
        IClienteDireccionRepositorio clienteDireccion) =>
        new RepositoriosInfoCliente(interviniente, cliente, contacto, clienteDireccion);

    [Fact]
    public void Constructor_ConRepositoriosNull_DeberiaLanzarArgumentNullException()
    {
        var consultarDatosPorSponsor = new ConsultarDatosClientePorSponsorCasoDeUso(
            Mock.Of<IVentaRepositorio>(),
            Mock.Of<IClienteRepositorio>(),
            Mock.Of<IIntervinienteRepositorio>(),
            Mock.Of<IContactoRepositorio>(),
            Mock.Of<IServicioCompania>(),
            Mock.Of<IServicioCatalogos>(),
            _mockLogger.Object);
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarInfoClienteCasoDeUso(
                null!,
                consultarDatosPorSponsor,
                new Mock<IServicioCatalogos>().Object,
                new Mock<IObtenerIdCompaniaUsuarioPort>().Object,
                new Mock<ILoggerPort>().Object,
                _mockVentaRepositorio.Object));
        Assert.Equal("repositorios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarDatosPorSponsorNull_DeberiaLanzarArgumentNullException()
    {
        var repositorios = CrearRepositorios(
            _mockIntervinienteRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockContactoRepositorio.Object,
            _mockClienteDireccionRepositorio.Object);
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarInfoClienteCasoDeUso(
                repositorios,
                null!,
                _mockServicioCatalogos.Object,
                _mockObtenerIdCompaniaUsuario.Object,
                _mockLogger.Object,
                _mockVentaRepositorio.Object));
        Assert.Equal("consultarDatosClientePorSponsorCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var consultarDatosPorSponsor = new ConsultarDatosClientePorSponsorCasoDeUso(
            Mock.Of<IVentaRepositorio>(),
            Mock.Of<IClienteRepositorio>(),
            Mock.Of<IIntervinienteRepositorio>(),
            Mock.Of<IContactoRepositorio>(),
            Mock.Of<IServicioCompania>(),
            Mock.Of<IServicioCatalogos>(),
            _mockLogger.Object);
        var repositorios = CrearRepositorios(
            _mockIntervinienteRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockContactoRepositorio.Object,
            _mockClienteDireccionRepositorio.Object);
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarInfoClienteCasoDeUso(
                repositorios,
                consultarDatosPorSponsor,
                null!,
                _mockObtenerIdCompaniaUsuario.Object,
                _mockLogger.Object,
                _mockVentaRepositorio.Object));
        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtenerIdCompaniaUsuarioNull_DeberiaLanzarArgumentNullException()
    {
        var consultarDatosPorSponsor = new ConsultarDatosClientePorSponsorCasoDeUso(
            Mock.Of<IVentaRepositorio>(),
            Mock.Of<IClienteRepositorio>(),
            Mock.Of<IIntervinienteRepositorio>(),
            Mock.Of<IContactoRepositorio>(),
            Mock.Of<IServicioCompania>(),
            Mock.Of<IServicioCatalogos>(),
            _mockLogger.Object);
        var repositorios = CrearRepositorios(
            _mockIntervinienteRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockContactoRepositorio.Object,
            _mockClienteDireccionRepositorio.Object);
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarInfoClienteCasoDeUso(
                repositorios,
                consultarDatosPorSponsor,
                _mockServicioCatalogos.Object,
                null!,
                _mockLogger.Object,
                _mockVentaRepositorio.Object));
        Assert.Equal("obtenerIdCompaniaUsuario", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var consultarDatosPorSponsor = new ConsultarDatosClientePorSponsorCasoDeUso(
            Mock.Of<IVentaRepositorio>(),
            Mock.Of<IClienteRepositorio>(),
            Mock.Of<IIntervinienteRepositorio>(),
            Mock.Of<IContactoRepositorio>(),
            Mock.Of<IServicioCompania>(),
            Mock.Of<IServicioCatalogos>(),
            _mockLogger.Object);
        var repositorios = CrearRepositorios(
            _mockIntervinienteRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockContactoRepositorio.Object,
            _mockClienteDireccionRepositorio.Object);
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarInfoClienteCasoDeUso(
                repositorios,
                consultarDatosPorSponsor,
                _mockServicioCatalogos.Object,
                _mockObtenerIdCompaniaUsuario.Object,
                null!,
                _mockVentaRepositorio.Object));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #region EjecutarAsync

    private ConsultarInfoClienteCasoDeUso CrearCasoDeUso()
    {
        var consultarDatosPorSponsor = new ConsultarDatosClientePorSponsorCasoDeUso(
            Mock.Of<IVentaRepositorio>(),
            Mock.Of<IClienteRepositorio>(),
            Mock.Of<IIntervinienteRepositorio>(),
            Mock.Of<IContactoRepositorio>(),
            Mock.Of<IServicioCompania>(),
            Mock.Of<IServicioCatalogos>(),
            _mockLogger.Object);
        return new ConsultarInfoClienteCasoDeUso(
            CrearRepositorios(
                _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockContactoRepositorio.Object,
                _mockClienteDireccionRepositorio.Object),
            consultarDatosPorSponsor,
            _mockServicioCatalogos.Object,
            _mockObtenerIdCompaniaUsuario.Object,
            _mockLogger.Object,
            _mockVentaRepositorio.Object);
    }

    [Fact]
    public async Task EjecutarAsync_SinNumeroIdentificacionNiIdCliente_DeberiaRetornarRespuestaConOpcionesSelectsSegunFlag()
    {
        var casoDeUso = CrearCasoDeUso();
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SaludSa.Ventas.Core.Certificado.Dominio.Servicios.CatalogoCompleto?)null);

        var requestSinOpciones = new ConsultarInfoClienteRequest { IncluirOpcionesSelects = false };
        var resultadoSinOpciones = await casoDeUso.EjecutarAsync(requestSinOpciones);

        Assert.NotNull(resultadoSinOpciones);
        Assert.Null(resultadoSinOpciones.OpcionesSelects);

        var requestConOpciones = new ConsultarInfoClienteRequest { IncluirOpcionesSelects = true };
        var resultadoConOpciones = await casoDeUso.EjecutarAsync(requestConOpciones);

        Assert.NotNull(resultadoConOpciones);
        Assert.NotNull(resultadoConOpciones.OpcionesSelects);
    }

    [Fact]
    public async Task EjecutarAsync_ConNumeroIdentificacionNoEncontrado_DeberiaRetornarRespuestaSinDatosDeCliente()
    {
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Interviniente?)null);
        var casoDeUso = CrearCasoDeUso();

        var request = new ConsultarInfoClienteRequest { NumeroIdentificacion = "9999999999", IncluirOpcionesSelects = false };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.DatosGenerales);
        Assert.Equal(string.Empty, resultado.DatosGenerales.Nombres);
        Assert.NotNull(resultado.DatosContacto);
        Assert.Empty(resultado.DatosContacto.Contactos);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdClienteNoEncontrado_DeberiaRetornarRespuestaSinDatosDeCliente()
    {
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente?)null);
        var casoDeUso = CrearCasoDeUso();
        var idCliente = Guid.NewGuid();

        var request = new ConsultarInfoClienteRequest { IdCliente = idCliente, IncluirOpcionesSelects = false };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.DatosGenerales);
        Assert.Equal(string.Empty, resultado.DatosGenerales.Nombres);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRegistrarErrorYRelanzar()
    {
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error base de datos"));
        var casoDeUso = CrearCasoDeUso();

        var request = new ConsultarInfoClienteRequest { NumeroIdentificacion = "123", IncluirOpcionesSelects = false };
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            casoDeUso.EjecutarAsync(request));

        Assert.Equal("Error base de datos", ex.Message);
        _mockLogger.Verify(
            x => x.Error(
                "Error al consultar información del cliente",
                ex,
                It.Is<Dictionary<string, string>>(d =>
                    d.ContainsKey("NumeroIdentificacion") && d.ContainsKey("IdCliente") && d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConClienteEncontrado_DeberiaRetornarRespuestaConDatosGeneralesYDirecciones()
    {
        var interviniente = CrearInterviniente();
        var cliente = CrearCliente(interviniente.IdIntervinientes);
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(interviniente.IdIntervinientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);
        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<Guid>(), It.IsAny<ConsultarContactosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());
        _mockClienteDireccionRepositorio
            .Setup(r => r.ConsultarActivasPorClienteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ClienteDireccion>());
        var catalogoConVariables = new SaludSa.Ventas.Core.Certificado.Dominio.Servicios.CatalogoCompleto
        {
            Codigo = "generos",
            Variables = new List<SaludSa.Ventas.Core.Certificado.Dominio.Servicios.CatalogoVariable>
            {
                new() { IdCatalogoDetalles = Guid.NewGuid(), Descripcion = "Masculino", EstaActiva = true }
            }
        };
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogoConVariables);

        var casoDeUso = CrearCasoDeUso();
        var request = new ConsultarInfoClienteRequest
        {
            NumeroIdentificacion = "1234567890",
            IncluirOpcionesSelects = true
        };

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.DatosGenerales);
        Assert.Equal("Juan", resultado.DatosGenerales.Nombres);
        Assert.Equal("Perez", resultado.DatosGenerales.Apellidos);
        Assert.NotNull(resultado.DireccionDomicilio);
        Assert.NotNull(resultado.DireccionLaboral);
        Assert.NotNull(resultado.DatosContacto);
        Assert.NotNull(resultado.OpcionesSelects);
    }

    [Fact]
    public async Task EjecutarPorCedulaAsync_CedulaVacia_DeberiaRetornarListaVacia()
    {
        var casoDeUso = CrearCasoDeUso();
        var request = new ConsultarInfoClienteRequest { IncluirOpcionesSelects = false };

        var resultado = await casoDeUso.EjecutarPorCedulaAsync("  ", request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarPorCedulaAsync_CedulaNull_DeberiaRetornarListaVacia()
    {
        var casoDeUso = CrearCasoDeUso();
        var request = new ConsultarInfoClienteRequest { IncluirOpcionesSelects = false };

        var resultado = await casoDeUso.EjecutarPorCedulaAsync(null!, request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarPorCedulaAsync_ConUnClienteEncontrado_DeberiaRetornarUnItem()
    {
        var interviniente = CrearInterviniente();
        var cliente = CrearCliente(interviniente.IdIntervinientes);
        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarIntervinientesFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Interviniente> { interviniente });
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(interviniente.IdIntervinientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);
        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<Guid>(), It.IsAny<ConsultarContactosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());
        _mockClienteDireccionRepositorio
            .Setup(r => r.ConsultarActivasPorClienteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ClienteDireccion>());
        var catalogoConVariables = new SaludSa.Ventas.Core.Certificado.Dominio.Servicios.CatalogoCompleto
        {
            Codigo = "generos",
            Variables = new List<SaludSa.Ventas.Core.Certificado.Dominio.Servicios.CatalogoVariable>
            {
                new() { IdCatalogoDetalles = Guid.NewGuid(), Descripcion = "Masculino", EstaActiva = true }
            }
        };
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogoConVariables);

        var casoDeUso = CrearCasoDeUso();
        var request = new ConsultarInfoClienteRequest { IncluirOpcionesSelects = false };

        var resultado = await casoDeUso.EjecutarPorCedulaAsync("1234567890", request);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal(cliente.IdClientes, resultado[0].IdCliente);
        Assert.NotNull(resultado[0].Info);
        Assert.NotNull(resultado[0].Info.DatosGenerales);
    }

    private static Interviniente CrearInterviniente()
    {
        var datos = new DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "CEDULA",
            NumeroIdentificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Perez",
            IdCatProvincia: "P1",
            IdCatCiudad: "C1",
            Direccion: "Calle 1",
            RazonSocial: null,
            NombreComercial: null,
            GiroNegocio: null,
            Telefono: "022345678",
            CorreoElectronico: "juan@test.com",
            Celular: null,
            IdAffinity: null);
        return new Interviniente(datos, "test");
    }

    private static ClienteEntidad CrearCliente(Guid idIntervinientes)
    {
        var config = new ClienteEntidad.ClienteConfiguracion
        {
            IdCatGenero = "M",
            IdCatEstadoCivil = "SOLTERO",
            IdCatNacionalidad = "EC",
            IdCatProvinciaResidencia = "P1",
            IdCatCiudadResidencia = "C1"
        };
        return new ClienteEntidad(idIntervinientes, config, "test");
    }

    #endregion
}
