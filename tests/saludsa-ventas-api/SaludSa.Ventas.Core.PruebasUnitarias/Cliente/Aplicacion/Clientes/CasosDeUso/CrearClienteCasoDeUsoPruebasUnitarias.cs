using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Entidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.Clientes.CasosDeUso;

/// <summary>
/// Pruebas unitarias para CrearClienteCasoDeUso
/// </summary>
public class CrearClienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IClienteRepositorio> _mockRepositorio;
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<ILogger<CrearClienteCasoDeUso>> _mockLogger;
    private readonly CrearClienteCasoDeUso _casoDeUso;

    public CrearClienteCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IClienteRepositorio>();
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockLogger = new Mock<ILogger<CrearClienteCasoDeUso>>();
        _casoDeUso = new CrearClienteCasoDeUso(
            _mockRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearClienteCasoDeUso(null!, _mockIntervinienteRepositorio.Object, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConIntervinienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearClienteCasoDeUso(_mockRepositorio.Object, null!, _mockLogger.Object));
        Assert.Equal("intervinienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearClienteCasoDeUso(_mockRepositorio.Object, _mockIntervinienteRepositorio.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConIntervinienteInexistente_DeberiaRetornarFallo()
    {
        var request = CrearRequestValido();
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(request.IdIntervinientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Interviniente?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontr", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConIntervinienteInactivo_DeberiaRetornarFallo()
    {
        var request = CrearRequestValido();
        var interviniente = CrearIntervinienteActivo();
        interviniente.MarcarEliminacion("test");

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(request.IdIntervinientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("inactivo", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConClienteActivoExistente_DeberiaRetornarFallo()
    {
        var request = CrearRequestValido();
        var interviniente = CrearIntervinienteActivo();
        var clienteExistente = CrearClienteActivo(request.IdIntervinientes);

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(request.IdIntervinientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);
        _mockRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(request.IdIntervinientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteExistente);

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("Ya existe un cliente activo", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConDatosValidos_DeberiaRetornarExito()
    {
        var request = CrearRequestValido();
        var interviniente = CrearIntervinienteActivo();

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(request.IdIntervinientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);
        _mockRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(request.IdIntervinientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Cliente?)null);
        _mockRepositorio
            .Setup(r => r.CrearAsync(It.IsAny<Entidades.Cliente>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Cliente c, CancellationToken _) => c);

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarFallo()
    {
        var request = CrearRequestValido();
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(request.IdIntervinientes, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al crear cliente", resultado.Error);
    }

    private static CrearClienteRequest CrearRequestValido()
    {
        return new CrearClienteRequest(
            IdIntervinientes: Guid.NewGuid(),
            IdCatGenero: "M",
            IdCatEstadoCivil: "SOLTERO",
            IdCatNacionalidad: "EC",
            IdCatProvinciaNacimiento: "PICH",
            FechaNacimiento: new DateTime(1990, 1, 1),
            IdCatProvinciaResidencia: "PICH",
            IdCatCiudadResidencia: "QUITO",
            IdCatOcupacion: "ING");
    }

    private static Entidades.Interviniente CrearIntervinienteActivo()
    {
        var datos = new Entidades.DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "CED",
            NumeroIdentificacion: "1234567890",
            Nombres: "Juan", Apellidos: "Perez",
            IdCatProvincia: "PICH", IdCatCiudad: "QUITO",
            Direccion: "Av. Test 123");
        return new Entidades.Interviniente(datos, "test");
    }

    private static Entidades.Cliente CrearClienteActivo(Guid idInterviniente)
    {
        var config = new Entidades.Cliente.ClienteConfiguracion { IdCatGenero = "M" };
        return new Entidades.Cliente(idInterviniente, config, "test");
    }
}
