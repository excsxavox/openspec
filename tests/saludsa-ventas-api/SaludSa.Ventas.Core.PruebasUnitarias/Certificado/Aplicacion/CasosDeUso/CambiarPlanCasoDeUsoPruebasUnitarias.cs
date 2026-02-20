using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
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

        _crearVentaCasoDeUso = new CrearVentaConClienteCasoDeUso(
            procesadorCliente,
            creadorVentaCompleta,
            new Mock<IIntervinienteRepositorio>().Object,
            new Mock<IClienteRepositorio>().Object,
            new Mock<IContactoRepositorio>().Object);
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
}
