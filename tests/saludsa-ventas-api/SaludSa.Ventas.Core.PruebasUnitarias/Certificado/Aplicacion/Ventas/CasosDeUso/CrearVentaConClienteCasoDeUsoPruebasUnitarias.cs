using System.Collections.Generic;
using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para CrearVentaConClienteCasoDeUso.
/// Caso de uso complejo con orquestación de contratante, titular, facturación y venta.
/// </summary>
public class CrearVentaConClienteCasoDeUsoPruebasUnitarias
{
    private readonly ProcesadorClienteHelper _procesadorCliente;
    private readonly CreadorVentaCompletaHelper _creadorVentaCompleta;
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IContactoRepositorio> _mockContactoRepositorio;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<IServicioUsuarios> _mockServicioUsuarios;
    private readonly Mock<IEnriquecerCertificadoRequestDesdeVentaConRegistroServicio> _mockRegistroAffinityPostVenta;

    public CrearVentaConClienteCasoDeUsoPruebasUnitarias()
    {
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockContactoRepositorio = new Mock<IContactoRepositorio>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockServicioUsuarios = new Mock<IServicioUsuarios>();
        _mockServicioUsuarios
            .Setup(s => s.ObtenerIdAffinityPorCompaniaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, false));
        _mockServicioCatalogos
            .Setup(s => s.ObtenerPlanesCompletosAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, PlanCompletoInfo>());
        _mockServicioCatalogos
            .Setup(s => s.ObtenerIdGrupoProductoCatalogoPorCodigoVariableAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int?)null);
        _mockRegistroAffinityPostVenta = new Mock<IEnriquecerCertificadoRequestDesdeVentaConRegistroServicio>();
        _mockRegistroAffinityPostVenta
            .Setup(s => s.RegistrarPersonaAffinityYPersistirEnVentaAsync(
                It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .Returns(Task.CompletedTask);

        _procesadorCliente = new ProcesadorClienteHelper(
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
        _creadorVentaCompleta = new CreadorVentaCompletaHelper(creadorVentaContext);
    }

    [Fact]
    public void Constructor_ConProcesadorClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearVentaConClienteCasoDeUso(
                null!, _creadorVentaCompleta, _mockServicioCatalogos.Object,
                _mockServicioUsuarios.Object,
                _mockRegistroAffinityPostVenta.Object,
                _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object, _mockContactoRepositorio.Object));
        Assert.Equal("procesadorCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCreadorVentaCompletaNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearVentaConClienteCasoDeUso(
                _procesadorCliente, null!, _mockServicioCatalogos.Object,
                _mockServicioUsuarios.Object,
                _mockRegistroAffinityPostVenta.Object,
                _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object, _mockContactoRepositorio.Object));
        Assert.Equal("creadorVentaCompleta", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearVentaConClienteCasoDeUso(
                _procesadorCliente, _creadorVentaCompleta, null!,
                _mockServicioUsuarios.Object,
                _mockRegistroAffinityPostVenta.Object,
                _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object, _mockContactoRepositorio.Object));
        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioUsuariosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearVentaConClienteCasoDeUso(
                _procesadorCliente, _creadorVentaCompleta, _mockServicioCatalogos.Object,
                null!,
                _mockRegistroAffinityPostVenta.Object,
                _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object, _mockContactoRepositorio.Object));
        Assert.Equal("servicioUsuarios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConRegistroPersonaAffinityPostVentaNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearVentaConClienteCasoDeUso(
                _procesadorCliente, _creadorVentaCompleta, _mockServicioCatalogos.Object,
                _mockServicioUsuarios.Object,
                null!,
                _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object, _mockContactoRepositorio.Object));
        Assert.Equal("registroPersonaAffinityPostVenta", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConIntervinienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearVentaConClienteCasoDeUso(
                _procesadorCliente, _creadorVentaCompleta, _mockServicioCatalogos.Object,
                _mockServicioUsuarios.Object,
                _mockRegistroAffinityPostVenta.Object,
                null!,
                _mockClienteRepositorio.Object, _mockContactoRepositorio.Object));
        Assert.Equal("intervinienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearVentaConClienteCasoDeUso(
                _procesadorCliente, _creadorVentaCompleta, _mockServicioCatalogos.Object,
                _mockServicioUsuarios.Object,
                _mockRegistroAffinityPostVenta.Object,
                _mockIntervinienteRepositorio.Object,
                null!, _mockContactoRepositorio.Object));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConContactoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearVentaConClienteCasoDeUso(
                _procesadorCliente, _creadorVentaCompleta, _mockServicioCatalogos.Object,
                _mockServicioUsuarios.Object,
                _mockRegistroAffinityPostVenta.Object,
                _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object, null!));
        Assert.Equal("contactoRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConEnricherAffinityNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearVentaConClienteCasoDeUso(
                _procesadorCliente, _creadorVentaCompleta, _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object, _mockContactoRepositorio.Object,
                null!));
        Assert.Equal("enricherAffinity", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_SinContratanteNiEmpresa_DeberiaRetornarFallo()
    {
        var casoDeUso = new CrearVentaConClienteCasoDeUso(
            _procesadorCliente, _creadorVentaCompleta, _mockServicioCatalogos.Object,
            _mockServicioUsuarios.Object,
            _mockRegistroAffinityPostVenta.Object,
            _mockIntervinienteRepositorio.Object, _mockClienteRepositorio.Object,
            _mockContactoRepositorio.Object,
            _mockEnricherAffinity.Object);

        var request = new CrearVentaConClienteRequest
        {
            Contratante = null,
            Empresa = null,
            Titular = null,
            Facturacion = null,
            Venta = null
        };

        var resultado = await casoDeUso.EjecutarAsync(request, Guid.NewGuid(), "test", CancellationToken.None);

        Assert.True(resultado.EsFallido);
    }
}
