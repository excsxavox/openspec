using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.Contactos.CasosDeUso;

/// <summary>
/// Pruebas unitarias para EliminarContactoCasoDeUso.
/// </summary>
public class EliminarContactoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IContactoRepositorio> _mockRepositorio;
    private readonly Mock<ILogger<EliminarContactoCasoDeUso>> _mockLogger;
    private readonly EliminarContactoCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias para EliminarContactoCasoDeUso.
    /// </summary>
    public EliminarContactoCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IContactoRepositorio>();
        _mockLogger = new Mock<ILogger<EliminarContactoCasoDeUso>>();
        _casoDeUso = new EliminarContactoCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EliminarContactoCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EliminarContactoCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConContactoActivoExistente_DeberiaRetornarExito()
    {
        var idContacto = Guid.NewGuid();
        var idCliente = Guid.NewGuid();
        var request = new EliminarContactoRequest(IdContactos: idContacto);

        var contactoExistente = new Contacto(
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
            .Setup(r => r.ObtenerPorIdAsync(idContacto, It.IsAny<CancellationToken>()))
            .ReturnsAsync(contactoExistente);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdConTrackingAsync(idContacto, It.IsAny<CancellationToken>()))
            .ReturnsAsync(contactoExistente);

        _mockRepositorio
            .Setup(r => r.ActualizarAsync(It.IsAny<Contacto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Contacto c, CancellationToken _) => c);

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
    }

    [Fact]
    public async Task EjecutarAsync_ConContactoNoExistente_DeberiaRetornarFallo()
    {
        var idContacto = Guid.NewGuid();
        var request = new EliminarContactoRequest(IdContactos: idContacto);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idContacto, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Contacto?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró el contacto", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConContactoInactivo_DeberiaRetornarFallo()
    {
        var idContacto = Guid.NewGuid();
        var idCliente = Guid.NewGuid();
        var request = new EliminarContactoRequest(IdContactos: idContacto);

        var contactoInactivo = new Contacto(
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
        contactoInactivo.Eliminar("test");

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idContacto, It.IsAny<CancellationToken>()))
            .ReturnsAsync(contactoInactivo);

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("ya está inactivo", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaRetornarFallo()
    {
        var idContacto = Guid.NewGuid();
        var request = new EliminarContactoRequest(IdContactos: idContacto);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idContacto, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al eliminar contacto", resultado.Error);
    }
}
