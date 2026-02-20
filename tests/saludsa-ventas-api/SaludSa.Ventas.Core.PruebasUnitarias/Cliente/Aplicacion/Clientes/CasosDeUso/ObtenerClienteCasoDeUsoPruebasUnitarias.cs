using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Entidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.Clientes.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ObtenerClienteCasoDeUso.
/// </summary>
public class ObtenerClienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IClienteRepositorio> _mockRepositorio;
    private readonly Mock<ILogger<ObtenerClienteCasoDeUso>> _mockLogger;
    private readonly ObtenerClienteCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias para ObtenerClienteCasoDeUso.
    /// </summary>
    public ObtenerClienteCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IClienteRepositorio>();
        _mockLogger = new Mock<ILogger<ObtenerClienteCasoDeUso>>();
        _casoDeUso = new ObtenerClienteCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerClienteCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerClienteCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConClienteExistenteYActivo_DeberiaRetornarExito()
    {
        var idCliente = Guid.NewGuid();
        var request = new ObtenerClienteRequest(IdClientes: idCliente);

        var cliente = new Entidades.Cliente(
            Guid.NewGuid(),
            new Entidades.Cliente.ClienteConfiguracion { IdCatGenero = "MASCULINO" },
            "test");

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.NotNull(resultado.Valor.Cliente);
    }

    [Fact]
    public async Task EjecutarAsync_ConClienteNoExistente_DeberiaRetornarFallo()
    {
        var idCliente = Guid.NewGuid();
        var request = new ObtenerClienteRequest(IdClientes: idCliente);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Cliente?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró el cliente", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConClienteInactivo_DeberiaRetornarFallo()
    {
        var idCliente = Guid.NewGuid();
        var request = new ObtenerClienteRequest(IdClientes: idCliente);

        var clienteInactivo = new Entidades.Cliente(
            Guid.NewGuid(),
            new Entidades.Cliente.ClienteConfiguracion { IdCatGenero = "MASCULINO" },
            "test");
        clienteInactivo.Eliminar("test");

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteInactivo);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("inactivo", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaRetornarFallo()
    {
        var idCliente = Guid.NewGuid();
        var request = new ObtenerClienteRequest(IdClientes: idCliente);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al obtener cliente", resultado.Error);
    }
}
