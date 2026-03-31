using System.Collections.Generic;
using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para CambiarPlanCasoDeUso.
/// </summary>
public class CambiarPlanCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioVenta> _mockServicioVenta;
    private readonly CrearVentaConClienteCasoDeUso _crearVentaCasoDeUso;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly CambiarPlanCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias
    /// </summary>
    public CambiarPlanCasoDeUsoPruebasUnitarias()
    {
        _mockServicioVenta = new Mock<IServicioVenta>();
        _mockLogger = new Mock<ILoggerPort>();

        var procesadorCliente = new ProcesadorClienteHelper(
            new Mock<IClienteRepositorio>().Object,
            new Mock<IIntervinienteRepositorio>().Object);

        var creadorVentaContext = new CreadorVentaCompletaContext(
            new Mock<IVentaRepositorio>().Object,
            new Mock<IMetodoPagoRepositorio>().Object,
            new Mock<IDocumentoRepositorio>().Object,
            new Mock<IInmuebleRepositorio>().Object,
            new Mock<IMetodoPagoClienteRepositorio>().Object,
            new Mock<IAgregarMetodoPagoClienteCasoDeUso>().Object,
            new Mock<ISeguridadGrpcClient>().Object);
        var creadorVentaCompleta = new CreadorVentaCompletaHelper(creadorVentaContext);

        var mockCatalogos = new Mock<IServicioCatalogos>();
        mockCatalogos
            .Setup(s => s.ObtenerPlanesCompletosAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, PlanCompletoInfo>());
        mockCatalogos
            .Setup(s => s.ObtenerIdGrupoProductoCatalogoPorCodigoVariableAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int?)null);
        var mockUsuarios = new Mock<IServicioUsuarios>();
        mockUsuarios
            .Setup(s => s.ObtenerIdAffinityPorCompaniaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, false, (Guid?)null));
        var mockEnriquecer = new Mock<IEnriquecerCertificadoRequestDesdeVentaConRegistroServicio>();
        mockEnriquecer
            .Setup(s => s.RegistrarPersonaAffinityYPersistirEnVentaAsync(
                It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _crearVentaCasoDeUso = new CrearVentaConClienteCasoDeUso(
            procesadorCliente,
            creadorVentaCompleta,
            mockCatalogos.Object,
            mockUsuarios.Object,
            mockEnriquecer.Object,
            new CrearVentaConClienteRepositoriosCliente(
                new Mock<IIntervinienteRepositorio>().Object,
                new Mock<IClienteRepositorio>().Object,
                new Mock<IContactoRepositorio>().Object));

        _casoDeUso = new CambiarPlanCasoDeUso(
            _mockServicioVenta.Object,
            _crearVentaCasoDeUso,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConServicioVentaNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CambiarPlanCasoDeUso(null!, _crearVentaCasoDeUso, _mockLogger.Object));
        Assert.Equal("servicioVenta", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCrearVentaCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CambiarPlanCasoDeUso(_mockServicioVenta.Object, null!, _mockLogger.Object));
        Assert.Equal("crearVentaConClienteCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CambiarPlanCasoDeUso(_mockServicioVenta.Object, _crearVentaCasoDeUso, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    /// <summary>
    /// Verifica que retorna fallo cuando la venta no existe
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConVentaNoExistente_DeberiaRetornarFallo()
    {
        var idVenta = Guid.NewGuid();
        var request = new CambiarPlanRequest(idVenta, new CrearVentaConClienteRequest());

        _mockServicioVenta
            .Setup(s => s.ObtenerEstadoActualAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync((VentaEstadoActual?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request, Guid.NewGuid(), "123", CancellationToken.None);

        Assert.True(resultado.EsFallido);
        Assert.Contains(idVenta.ToString(), resultado.Error);
    }

    /// <summary>
    /// Verifica que retorna fallo cuando ocurre una excepcion inesperada
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarFallo()
    {
        var idVenta = Guid.NewGuid();
        var request = new CambiarPlanRequest(idVenta, new CrearVentaConClienteRequest());

        _mockServicioVenta
            .Setup(s => s.ObtenerEstadoActualAsync(idVenta, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(request, Guid.NewGuid(), "usuario", CancellationToken.None);

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error de prueba", resultado.Error);
        _mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<Exception>(), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    /// <summary>
    /// Verifica que no se intenta cambiar el estado de la venta origen (cambio de plan solo crea la nueva venta).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConVentaExistente_NoDebeInvocarActualizarEstadoAsync()
    {
        var idVenta = Guid.NewGuid();
        var request = new CambiarPlanRequest(idVenta, new CrearVentaConClienteRequest());

        _mockServicioVenta
            .Setup(s => s.ObtenerEstadoActualAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VentaEstadoActual
            {
                VentaId = idVenta,
                EstadoActual = "PENDIENTE",
                FechaCambio = DateTime.UtcNow
            });

        await _casoDeUso.EjecutarAsync(request, Guid.NewGuid(), Guid.NewGuid().ToString(), CancellationToken.None);

        _mockServicioVenta.Verify(
            s => s.ActualizarEstadoAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<string?>(),
                It.IsAny<long?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
