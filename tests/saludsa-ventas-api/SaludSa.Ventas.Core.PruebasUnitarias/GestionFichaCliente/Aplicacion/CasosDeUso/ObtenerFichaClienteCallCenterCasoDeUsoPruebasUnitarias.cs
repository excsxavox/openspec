using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;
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
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly List<IFichaClienteCallCenterManejador> _manejadores;

    public ObtenerFichaClienteCallCenterCasoDeUsoPruebasUnitarias()
    {
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _manejadores = new List<IFichaClienteCallCenterManejador>();
    }

    private ObtenerFichaClienteCallCenterCasoDeUso CrearCasoDeUso()
    {
        return new ObtenerFichaClienteCallCenterCasoDeUso(
            _mockClienteRepositorio.Object,
            _manejadores,
            _mockLogger.Object);
    }

    /// <summary>
    /// Crea un cliente con IdAffinity para usar en pruebas.
    /// </summary>
    private static SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente CrearClienteConIdAffinity(int idAffinity)
    {
        var config = new SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente.ClienteConfiguracion { IdAffinity = idAffinity };
        return new SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente(Guid.NewGuid(), config, "test");
    }

    #region Constructor

    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerFichaClienteCallCenterCasoDeUso(
                null!,
                _manejadores,
                _mockLogger.Object));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConManejadoresNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerFichaClienteCallCenterCasoDeUso(
                _mockClienteRepositorio.Object,
                null!,
                _mockLogger.Object));
        Assert.Equal("manejadores", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerFichaClienteCallCenterCasoDeUso(
                _mockClienteRepositorio.Object,
                _manejadores,
                null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region EjecutarAsync

    [Fact]
    public async Task EjecutarAsync_ClienteNoEncontrado_DeberiaRetornarRespuestaConItemsVacios()
    {
        var idCliente = Guid.NewGuid();
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente?)null);

        var casoDeUso = CrearCasoDeUso();
        var request = new FichaClienteCallCenterRequest(idCliente);

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Items);
        Assert.Empty(resultado.Items);
    }

    [Fact]
    public async Task EjecutarAsync_ClienteSinIdAffinity_DeberiaRetornarRespuestaConItemsVacios()
    {
        var idCliente = Guid.NewGuid();
        var config = new SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente.ClienteConfiguracion { IdAffinity = null };
        var cliente = new SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente(Guid.NewGuid(), config, "test");
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        var casoDeUso = CrearCasoDeUso();
        var request = new FichaClienteCallCenterRequest(idCliente);

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Items);
        Assert.Empty(resultado.Items);
    }

    [Fact]
    public async Task EjecutarAsync_ClienteConIdAffinity_SinManejadores_DeberiaRetornarRespuestaConItemsVacios()
    {
        var idCliente = Guid.NewGuid();
        var cliente = CrearClienteConIdAffinity(456);
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        var casoDeUso = CrearCasoDeUso();
        var request = new FichaClienteCallCenterRequest(idCliente);

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Items);
        Assert.Empty(resultado.Items);
    }

    [Fact]
    public async Task EjecutarAsync_ClienteConIdAffinity_ConManejadores_DeberiaInvocarManejadoresYRetornarItems()
    {
        var idCliente = Guid.NewGuid();
        const int idAffinity = 789;
        var cliente = CrearClienteConIdAffinity(idAffinity);
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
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
        var request = new FichaClienteCallCenterRequest(idCliente);

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Items);
        Assert.Equal(2, resultado.Items.Count);
        Assert.Equal("tipo1", resultado.Items[0].Tipo);
        Assert.Equal("tipo2", resultado.Items[1].Tipo);
        mockManejador1.Verify(
            m => m.ObtenerItemAsync(idAffinity.ToString(), It.IsAny<CancellationToken>()),
            Times.Once);
        mockManejador2.Verify(
            m => m.ObtenerItemAsync(idAffinity.ToString(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion
}
