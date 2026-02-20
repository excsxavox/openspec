using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.Contactos.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarContactosCasoDeUso.
/// </summary>
public class ConsultarContactosCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IContactoRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarContactosCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias para ConsultarContactosCasoDeUso.
    /// </summary>
    public ConsultarContactosCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IContactoRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarContactosCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarContactosCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarContactosCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var idCliente = Guid.NewGuid();
        var request = new ConsultarContactosRequest();

        var contacto = new Contacto(
            idCliente,
            new Contacto.ContactoConfiguracion
            {
                IdCatTipoContacto = "CONTACTO",
                Identificacion = "1234567890",
                Nombres = "Juan",
                Apellidos = "Perez",
                Correo = "juan@test.com",
                Telefonos = "0999999999"
            },
            "test");

        _mockRepositorio
            .Setup(r => r.ConsultarAsync(
                idCliente,
                It.IsAny<ConsultarContactosFiltros>(),
                1, 10,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Contacto> { contacto }, 1));

        var resultado = await _casoDeUso.EjecutarAsync(idCliente, request, 1, 10);

        Assert.NotNull(resultado);
        Assert.True(resultado.EsPaginada);
        Assert.Single(resultado.Datos);
        Assert.Equal(1, resultado.TotalRegistros);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarRespuestaSinPaginacion()
    {
        var idCliente = Guid.NewGuid();
        var request = new ConsultarContactosRequest();

        _mockRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                idCliente,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        var resultado = await _casoDeUso.EjecutarAsync(idCliente, request, null, null);

        Assert.NotNull(resultado);
        Assert.False(resultado.EsPaginada);
        Assert.Empty(resultado.Datos);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaRegistrarErrorYRelanzar()
    {
        var idCliente = Guid.NewGuid();
        var request = new ConsultarContactosRequest();

        _mockRepositorio
            .Setup(r => r.ConsultarAsync(
                idCliente,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(idCliente, request, 1, 10));

        _mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
