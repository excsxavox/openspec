using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.Contactos.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ObtenerContactoCasoDeUso.
/// </summary>
public class ObtenerContactoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IContactoRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerContactoCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias para ObtenerContactoCasoDeUso.
    /// </summary>
    public ObtenerContactoCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IContactoRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ObtenerContactoCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerContactoCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerContactoCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConContactoExistenteYActivo_DeberiaRetornarExito()
    {
        var idContacto = Guid.NewGuid();
        var idCliente = Guid.NewGuid();
        var request = new ObtenerContactoRequest(IdContactos: idContacto);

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
            .Setup(r => r.ObtenerPorIdAsync(idContacto, It.IsAny<CancellationToken>()))
            .ReturnsAsync(contacto);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.NotNull(resultado.Valor.Contacto);
    }

    [Fact]
    public async Task EjecutarAsync_ConContactoNoExistente_DeberiaRetornarFallo()
    {
        var idContacto = Guid.NewGuid();
        var request = new ObtenerContactoRequest(IdContactos: idContacto);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idContacto, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Contacto?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró el contacto", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConContactoInactivo_DeberiaRetornarFallo()
    {
        var idContacto = Guid.NewGuid();
        var idCliente = Guid.NewGuid();
        var request = new ObtenerContactoRequest(IdContactos: idContacto);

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

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("inactivo", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaRetornarFallo()
    {
        var idContacto = Guid.NewGuid();
        var request = new ObtenerContactoRequest(IdContactos: idContacto);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idContacto, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al obtener contacto", resultado.Error);
    }
}
