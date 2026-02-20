using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Entidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.Clientes.CasosDeUso;

/// <summary>
/// Pruebas unitarias para EliminarClienteCasoDeUso
/// </summary>
public class EliminarClienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IClienteRepositorio> _mockRepositorio;
    private readonly Mock<IContactoRepositorio> _mockContactoRepositorio;
    private readonly Mock<ILogger<EliminarClienteCasoDeUso>> _mockLogger;
    private readonly EliminarClienteCasoDeUso _casoDeUso;

    public EliminarClienteCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IClienteRepositorio>();
        _mockContactoRepositorio = new Mock<IContactoRepositorio>();
        _mockLogger = new Mock<ILogger<EliminarClienteCasoDeUso>>();
        _casoDeUso = new EliminarClienteCasoDeUso(
            _mockRepositorio.Object,
            _mockContactoRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EliminarClienteCasoDeUso(null!, _mockContactoRepositorio.Object, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConContactoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EliminarClienteCasoDeUso(_mockRepositorio.Object, null!, _mockLogger.Object));
        Assert.Equal("contactoRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EliminarClienteCasoDeUso(_mockRepositorio.Object, _mockContactoRepositorio.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConClienteInexistente_DeberiaRetornarFallo()
    {
        var request = new EliminarClienteRequest(IdClientes: Guid.NewGuid());

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(request.IdClientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Cliente?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró el cliente", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConClienteYaInactivo_DeberiaRetornarFallo()
    {
        var clienteInactivo = CrearClienteInactivo();
        var request = new EliminarClienteRequest(IdClientes: clienteInactivo.IdClientes);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(clienteInactivo.IdClientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteInactivo);

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("ya está inactivo", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConContactosActivos_DeberiaRetornarFallo()
    {
        var clienteActivo = CrearClienteActivo();
        var request = new EliminarClienteRequest(IdClientes: clienteActivo.IdClientes);

        var contactoActivo = CrearContactoActivo(clienteActivo.IdClientes);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(clienteActivo.IdClientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteActivo);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                clienteActivo.IdClientes,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto> { contactoActivo });

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("contactos activos", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_SinContactosActivos_DeberiaRetornarExito()
    {
        var clienteActivo = CrearClienteActivo();
        var request = new EliminarClienteRequest(IdClientes: clienteActivo.IdClientes);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(clienteActivo.IdClientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteActivo);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                clienteActivo.IdClientes,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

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
        var request = new EliminarClienteRequest(IdClientes: Guid.NewGuid());

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(request.IdClientes, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al eliminar cliente", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConTrackingNull_DeberiaRetornarFallo()
    {
        var clienteActivo = CrearClienteActivo();
        var request = new EliminarClienteRequest(IdClientes: clienteActivo.IdClientes);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(clienteActivo.IdClientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteActivo);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                clienteActivo.IdClientes,
                It.IsAny<ConsultarContactosFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdConTrackingAsync(clienteActivo.IdClientes, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Cliente?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró el cliente", resultado.Error);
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

    private static Contacto CrearContactoActivo(Guid idClientes)
    {
        var configuracion = new Contacto.ContactoConfiguracion
        {
            IdCatTipoContacto = "CONTACTO",
            Identificacion = "1234567890",
            Nombres = "Juan",
            Apellidos = "Perez",
            Correo = "juan@test.com",
            Telefonos = "0991234567"
        };
        return new Contacto(idClientes, configuracion, "test");
    }
}
