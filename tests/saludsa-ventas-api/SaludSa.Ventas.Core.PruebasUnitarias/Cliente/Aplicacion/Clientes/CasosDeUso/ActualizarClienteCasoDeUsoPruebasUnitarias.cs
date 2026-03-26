using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Entidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.Clientes.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ActualizarClienteCasoDeUso
/// </summary>
public class ActualizarClienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IClienteRepositorio> _mockRepositorio;
    private readonly Mock<ILogger<ActualizarClienteCasoDeUso>> _mockLogger;
    private readonly ActualizarClienteCasoDeUso _casoDeUso;

    public ActualizarClienteCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IClienteRepositorio>();
        _mockLogger = new Mock<ILogger<ActualizarClienteCasoDeUso>>();
        _casoDeUso = new ActualizarClienteCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarClienteCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarClienteCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConClienteInexistente_DeberiaRetornarFallo()
    {
        var request = CrearRequestValido();

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(request.IdClientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Cliente?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró el cliente", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConClienteInactivo_DeberiaRetornarFallo()
    {
        var request = CrearRequestValido();
        var clienteInactivo = CrearClienteInactivo();

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(request.IdClientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteInactivo);

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("inactivo", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConDatosValidos_DeberiaRetornarExito()
    {
        var clienteActivo = CrearClienteActivo();
        var request = new ActualizarClienteRequest(
            IdClientes: clienteActivo.IdClientes,
            IdCatGenero: "F",
            IdCatEstadoCivil: "CASADO",
            IdCatNacionalidad: "EC",
            IdCatProvinciaNacimiento: "GUAY",
            FechaNacimiento: new DateTime(1985, 5, 15),
            IdCatProvinciaResidencia: "GUAY",
            IdCatCiudadResidencia: "GUAYAQUIL",
            IdCatOcupacion: "MED");

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(clienteActivo.IdClientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteActivo);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdConTrackingAsync(clienteActivo.IdClientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteActivo);

        _mockRepositorio
            .Setup(r => r.ActualizarAsync(It.IsAny<Entidades.Cliente>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Cliente c, CancellationToken _) => c);

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(clienteActivo.IdClientes, resultado.Valor!.IdClientes);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarFallo()
    {
        var request = CrearRequestValido();

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(request.IdClientes, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al actualizar cliente", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConTrackingNull_DeberiaRetornarFallo()
    {
        var clienteActivo = CrearClienteActivo();
        var request = new ActualizarClienteRequest(
            IdClientes: clienteActivo.IdClientes,
            IdCatGenero: "M",
            IdCatEstadoCivil: "SOLTERO",
            IdCatNacionalidad: "EC",
            IdCatProvinciaNacimiento: "PICH",
            FechaNacimiento: new DateTime(1990, 1, 1),
            IdCatProvinciaResidencia: "PICH",
            IdCatCiudadResidencia: "QUITO",
            IdCatOcupacion: "ING");

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(clienteActivo.IdClientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteActivo);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdConTrackingAsync(clienteActivo.IdClientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Cliente?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró el cliente", resultado.Error);
    }

    private static ActualizarClienteRequest CrearRequestValido()
    {
        return new ActualizarClienteRequest(
            IdClientes: Guid.NewGuid(),
            IdCatGenero: "M",
            IdCatEstadoCivil: "SOLTERO",
            IdCatNacionalidad: "EC",
            IdCatProvinciaNacimiento: "PICH",
            FechaNacimiento: new DateTime(1990, 1, 1),
            IdCatProvinciaResidencia: "PICH",
            IdCatCiudadResidencia: "QUITO",
            IdCatOcupacion: "ING");
    }

    private static Entidades.Cliente CrearClienteActivo()
    {
        var configuracion = new Entidades.Cliente.ClienteConfiguracion
        {
            IdCatGenero = "M",
            IdCatEstadoCivil = "SOLTERO",
            IdCatNacionalidad = "EC",
            IdCatProvinciaNacimiento = "PICH",
            FechaNacimiento = new DateTime(1990, 1, 1),
            IdCatProvinciaResidencia = "PICH",
            IdCatCiudadResidencia = "QUITO",
            IdCatOcupacion = "ING"
        };
        return new Entidades.Cliente(Guid.NewGuid(), configuracion, "test");
    }

    private static Entidades.Cliente CrearClienteInactivo()
    {
        var cliente = CrearClienteActivo();
        cliente.MarcarEliminacion("test");
        return cliente;
    }
}
