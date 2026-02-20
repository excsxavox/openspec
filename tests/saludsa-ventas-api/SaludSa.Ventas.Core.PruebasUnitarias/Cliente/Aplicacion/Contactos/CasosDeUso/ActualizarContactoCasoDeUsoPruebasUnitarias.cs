using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.Contactos.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ActualizarContactoCasoDeUso.
/// </summary>
public class ActualizarContactoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IContactoRepositorio> _mockRepositorio;
    private readonly Mock<ILogger<ActualizarContactoCasoDeUso>> _mockLogger;
    private readonly ActualizarContactoCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias para ActualizarContactoCasoDeUso.
    /// </summary>
    public ActualizarContactoCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IContactoRepositorio>();
        _mockLogger = new Mock<ILogger<ActualizarContactoCasoDeUso>>();
        _casoDeUso = new ActualizarContactoCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarContactoCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarContactoCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConDatosValidos_DeberiaRetornarExito()
    {
        var idContacto = Guid.NewGuid();
        var idCliente = Guid.NewGuid();
        var request = new ActualizarContactoRequest(
            IdContactos: idContacto,
            IdCatTipoContacto: "CONTACTO",
            Identificacion: "1234567890",
            Nombres: "Juan Actualizado",
            Apellidos: "Perez Actualizado",
            Correo: "juan.new@test.com",
            Telefonos: "0999888777");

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
    public async Task EjecutarAsync_ConIdentificacionVacia_DeberiaRetornarFallo()
    {
        var request = new ActualizarContactoRequest(
            IdContactos: Guid.NewGuid(),
            IdCatTipoContacto: "CONTACTO",
            Identificacion: "",
            Nombres: "Juan",
            Apellidos: "Perez",
            Correo: "juan@test.com",
            Telefonos: "0999999999");

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("identificación es requerida", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConContactoNoExistente_DeberiaRetornarFallo()
    {
        var idContacto = Guid.NewGuid();
        var request = new ActualizarContactoRequest(
            IdContactos: idContacto,
            IdCatTipoContacto: "CONTACTO",
            Identificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Perez",
            Correo: "juan@test.com",
            Telefonos: "0999999999");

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
        var request = new ActualizarContactoRequest(
            IdContactos: idContacto,
            IdCatTipoContacto: "CONTACTO",
            Identificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Perez",
            Correo: "juan@test.com",
            Telefonos: "0999999999");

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
        Assert.Contains("inactivo", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaRetornarFallo()
    {
        var idContacto = Guid.NewGuid();
        var request = new ActualizarContactoRequest(
            IdContactos: idContacto,
            IdCatTipoContacto: "CONTACTO",
            Identificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Perez",
            Correo: "juan@test.com",
            Telefonos: "0999999999");

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idContacto, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(request, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al actualizar contacto", resultado.Error);
    }
}
