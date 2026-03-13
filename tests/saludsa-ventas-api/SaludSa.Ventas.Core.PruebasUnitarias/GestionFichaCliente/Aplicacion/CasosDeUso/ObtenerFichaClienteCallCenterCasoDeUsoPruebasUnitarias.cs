using Moq;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;
using IntervinienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Interviniente;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using Xunit;

namespace SaludSa.Ventas.Core.PruebasUnitarias.GestionFichaCliente.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerFichaClienteCallCenterCasoDeUso"/>.
/// </summary>
public class ObtenerFichaClienteCallCenterCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly List<IFichaClienteCallCenterManejador> _manejadores;
    private readonly Mock<IServicioUsuarios> _mockServicioUsuarios;

    public ObtenerFichaClienteCallCenterCasoDeUsoPruebasUnitarias()
    {
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _manejadores = new List<IFichaClienteCallCenterManejador>();
        _mockServicioUsuarios = new Mock<IServicioUsuarios>();
    }

    private ObtenerFichaClienteCallCenterCasoDeUso CrearCasoDeUso()
    {
        return new ObtenerFichaClienteCallCenterCasoDeUso(
            _mockIntervinienteRepositorio.Object,
            _mockClienteRepositorio.Object,
            _manejadores,
            _mockServicioUsuarios.Object);
    }

    /// <summary>
    /// Crea un cliente con IdAffinity para usar en pruebas.
    /// </summary>
    private static ClienteEntity CrearClienteConIdAffinity(int idAffinity)
    {
        var config = new ClienteEntity.ClienteConfiguracion { IdAffinity = idAffinity };
        return new ClienteEntity(Guid.NewGuid(), config, "test");
    }

    #region Constructor

    [Fact]
    public void Constructor_ConIntervinienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerFichaClienteCallCenterCasoDeUso(null!, _mockClienteRepositorio.Object, _manejadores, _mockServicioUsuarios.Object));
        Assert.Equal("intervinienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerFichaClienteCallCenterCasoDeUso(_mockIntervinienteRepositorio.Object, null!, _manejadores, _mockServicioUsuarios.Object));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConManejadoresNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerFichaClienteCallCenterCasoDeUso(_mockIntervinienteRepositorio.Object, _mockClienteRepositorio.Object, null!, _mockServicioUsuarios.Object));
        Assert.Equal("manejadores", ex.ParamName);
    }

    #endregion

    #region EjecutarAsync

    [Fact]
    public async Task EjecutarAsync_CedulaVacia_DeberiaRetornarResultadosVacios()
    {
        var casoDeUso = CrearCasoDeUso();
        var request = new FichaClienteCallCenterRequest("   ");

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado.Resultados);
        Assert.Empty(resultado.Resultados);
        _mockIntervinienteRepositorio.Verify(
            r => r.ConsultarTodosAsync(It.IsAny<ConsultarIntervinientesFiltros>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_SinIntervinientesConEsaCedula_DeberiaRetornarResultadosVacios()
    {
        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarIntervinientesFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Interviniente>());

        var casoDeUso = CrearCasoDeUso();
        var request = new FichaClienteCallCenterRequest("1802956159");

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado.Resultados);
        Assert.Empty(resultado.Resultados);
    }

    private static IntervinienteEntity CrearInterviniente(string numeroIdentificacion = "1802956159")
    {
        var datos = new DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "C",
            NumeroIdentificacion: numeroIdentificacion,
            Nombres: "Nombre",
            Apellidos: "Apellido",
            IdCatProvincia: null,
            IdCatCiudad: null,
            Direccion: "Calle 1");
        return new IntervinienteEntity(datos, "test");
    }

    [Fact]
    public async Task EjecutarAsync_IntervinienteSinClienteConIdAffinity_DeberiaOmitirEseInterviniente()
    {
        var interviniente = CrearInterviniente();
        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarIntervinientesFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<IntervinienteEntity> { interviniente });
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(interviniente.IdIntervinientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ClienteEntity?)null);

        var casoDeUso = CrearCasoDeUso();
        var request = new FichaClienteCallCenterRequest("1802956159");

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado.Resultados);
        Assert.Empty(resultado.Resultados);
    }

    [Fact]
    public async Task EjecutarAsync_ClienteSinIdAffinity_DeberiaOmitirEseCliente()
    {
        var interviniente = CrearInterviniente();
        var clienteSinAffinity = new ClienteEntity(Guid.NewGuid(), new ClienteEntity.ClienteConfiguracion { IdAffinity = null }, "test");
        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarIntervinientesFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<IntervinienteEntity> { interviniente });
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(interviniente.IdIntervinientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteSinAffinity);

        var casoDeUso = CrearCasoDeUso();
        var request = new FichaClienteCallCenterRequest("1802956159");

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado.Resultados);
        Assert.Empty(resultado.Resultados);
    }

    [Fact]
    public async Task EjecutarAsync_UnIntervinienteConIdAffinity_SinManejadores_DeberiaRetornarUnaFichaConItemsVacios()
    {
        var interviniente = CrearInterviniente();
        var cliente = CrearClienteConIdAffinity(456);
        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarIntervinientesFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Interviniente> { interviniente });
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(interviniente.IdIntervinientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        var casoDeUso = CrearCasoDeUso();
        var request = new FichaClienteCallCenterRequest("1802956159");

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado.Resultados);
        var ficha = Assert.Single(resultado.Resultados);
        Assert.NotNull(ficha.Items);
        Assert.Empty(ficha.Items);
        Assert.Equal("456", ficha.CodigoAffinity);
    }

    [Fact]
    public async Task EjecutarAsync_UnIntervinienteConIdAffinity_ConManejadores_DeberiaInvocarManejadoresYRetornarUnaFicha()
    {
        const int idAffinity = 789;
        var interviniente = CrearInterviniente();
        var cliente = CrearClienteConIdAffinity(idAffinity);
        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarIntervinientesFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<IntervinienteEntity> { interviniente });
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(interviniente.IdIntervinientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        var item1 = new FichaClienteCallCenterItem("tipo1", new { a = 1 });
        var item2 = new FichaClienteCallCenterItem("tipo2", new { b = 2 });
        var mockManejador1 = new Mock<IFichaClienteCallCenterManejador>();
        mockManejador1
            .Setup(m => m.ObtenerItemAsync(idAffinity.ToString(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(item1);
        var mockManejador2 = new Mock<IFichaClienteCallCenterManejador>();
        mockManejador2
            .Setup(m => m.ObtenerItemAsync(idAffinity.ToString(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(item2);
        _manejadores.Add(mockManejador1.Object);
        _manejadores.Add(mockManejador2.Object);

        var casoDeUso = CrearCasoDeUso();
        var request = new FichaClienteCallCenterRequest("1802956159");

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado.Resultados);
        var ficha = Assert.Single(resultado.Resultados);
        Assert.Equal(2, ficha.Items.Count);
        Assert.Equal("tipo1", ficha.Items[0].Tipo);
        Assert.Equal("tipo2", ficha.Items[1].Tipo);
        mockManejador1.Verify(
            m => m.ObtenerItemAsync(idAffinity.ToString(), It.IsAny<CancellationToken>()),
            Times.Once);
        mockManejador2.Verify(
            m => m.ObtenerItemAsync(idAffinity.ToString(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_CincoIntervinientesConIdAffinity_DeberiaRetornarCincoFichasYLlamarExternalCincoVeces()
    {
        const int idAffinityBase = 100;
        var intervinientes = new List<IntervinienteEntity>();
        for (int i = 0; i < 5; i++)
        {
            var interviniente = CrearInterviniente();
            intervinientes.Add(interviniente);
            var cli = CrearClienteConIdAffinity(idAffinityBase + i);
            _mockClienteRepositorio
                .Setup(r => r.ObtenerPorIdIntervinienteAsync(interviniente.IdIntervinientes, It.IsAny<CancellationToken>()))
                .ReturnsAsync(cli);
        }
        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarIntervinientesFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(intervinientes);

        var mockManejador = new Mock<IFichaClienteCallCenterManejador>();
        mockManejador
            .Setup(m => m.ObtenerItemAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FichaClienteCallCenterItem("tipo", new { }));
        _manejadores.Add(mockManejador.Object);

        var casoDeUso = CrearCasoDeUso();
        var request = new FichaClienteCallCenterRequest("1802956159");

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado.Resultados);
        Assert.Equal(5, resultado.Resultados.Count);
        mockManejador.Verify(
            m => m.ObtenerItemAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Exactly(5));
    }

    #endregion
}
