using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Xunit;
using Venta = SaludSa.Ventas.Core.Certificado.Entidades.Venta;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerDetalleVentaFichaClienteCasoDeUso"/>.
/// </summary>
public class ObtenerDetalleVentaFichaClienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IObtenerFichaVentaClienteCasoDeUso> _mockObtenerFicha;
    private readonly Mock<IVentaRepositorio> _mockVentaRepositorio;
    private readonly Mock<IInmuebleRepositorio> _mockInmuebleRepositorio;
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<IContactoRepositorio> _mockContactoRepositorio;
    private readonly Mock<IObtencionDatosAgenciaAsesorServicio> _mockObtencionDatosAgenciaAsesor;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<ILoggerPort> _mockLoggerEventGrid;

    public ObtenerDetalleVentaFichaClienteCasoDeUsoPruebasUnitarias()
    {
        _mockObtenerFicha = new Mock<IObtenerFichaVentaClienteCasoDeUso>();
        _mockVentaRepositorio = new Mock<IVentaRepositorio>();
        _mockInmuebleRepositorio = new Mock<IInmuebleRepositorio>();
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockContactoRepositorio = new Mock<IContactoRepositorio>();
        _mockObtencionDatosAgenciaAsesor = new Mock<IObtencionDatosAgenciaAsesorServicio>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockLoggerEventGrid = new Mock<ILoggerPort>();
        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<Guid>(), It.IsAny<ConsultarContactosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());
        _mockServicioCatalogos
            .Setup(s => s.ObtenerIdCatalogoDetallePorCodigoVariableAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
    }

    private ObtenerDetalleVentaFichaClienteCasoDeUso CrearCasoDeUso(
        IObtenerFichaVentaClienteCasoDeUso obtenerFicha,
        IVentaRepositorio ventaRepositorio,
        IInmuebleRepositorio inmuebleRepositorio,
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        IObtencionDatosAgenciaAsesorServicio obtencionDatosAgenciaAsesor,
        IServicioCatalogos servicioCatalogos,
        ILoggerPort loggerEventGrid) =>
        new ObtenerDetalleVentaFichaClienteCasoDeUso(
            obtenerFicha,
            new RepositoriosDetalleVentaFichaCliente(
                ventaRepositorio,
                inmuebleRepositorio,
                clienteRepositorio,
                intervinienteRepositorio,
                _mockContactoRepositorio.Object),
            obtencionDatosAgenciaAsesor,
            servicioCatalogos,
            loggerEventGrid);

    private static (InformacionProductoDto?, IInformacionContratanteDto?, IInformacionTitularDto?, DatosFacturacionDto?) FichaNula() =>
        (null, null, null, null);

    #region Constructor

    [Fact]
    public void Constructor_ConObtenerFichaVentaClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(
                null!,
                _mockVentaRepositorio.Object,
                _mockInmuebleRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                _mockObtencionDatosAgenciaAsesor.Object,
                _mockServicioCatalogos.Object,
                _mockLoggerEventGrid.Object));
        Assert.Equal("obtenerFichaVentaCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConVentaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(
                _mockObtenerFicha.Object,
                null!,
                _mockInmuebleRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                _mockObtencionDatosAgenciaAsesor.Object,
                _mockServicioCatalogos.Object,
                _mockLoggerEventGrid.Object));
        Assert.Equal("repositorios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(
                _mockObtenerFicha.Object,
                _mockVentaRepositorio.Object,
                _mockInmuebleRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                _mockObtencionDatosAgenciaAsesor.Object,
                null!,
                _mockLoggerEventGrid.Object));
        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConContactoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDetalleVentaFichaClienteCasoDeUso(
                _mockObtenerFicha.Object,
                new RepositoriosDetalleVentaFichaCliente(
                    _mockVentaRepositorio.Object,
                    _mockInmuebleRepositorio.Object,
                    _mockClienteRepositorio.Object,
                    _mockIntervinienteRepositorio.Object,
                    null!),
                _mockObtencionDatosAgenciaAsesor.Object,
                _mockServicioCatalogos.Object,
                _mockLoggerEventGrid.Object));
        Assert.Equal("repositorios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerEventGridNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(
                _mockObtenerFicha.Object,
                _mockVentaRepositorio.Object,
                _mockInmuebleRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                _mockObtencionDatosAgenciaAsesor.Object,
                _mockServicioCatalogos.Object,
                null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region EjecutarAsync

    [Fact]
    public async Task EjecutarAsync_ConFichaVaciaYVentaNull_DeberiaRetornarRespuestaConPropiedadesNull()
    {
        _mockObtenerFicha
            .Setup(s => s.EjecutarAsync(It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(FichaNula()));
        _mockServicioCatalogos
            .Setup(s => s.ObtenerValoresEstadoParaFiltroAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((List<string>?)null);
        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta>());

        var casoDeUso = CrearCasoDeUso(
            _mockObtenerFicha.Object,
            _mockVentaRepositorio.Object,
            _mockInmuebleRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockObtencionDatosAgenciaAsesor.Object,
            _mockServicioCatalogos.Object,
            _mockLoggerEventGrid.Object);

        var idCliente = Guid.NewGuid();
        var result = await casoDeUso.EjecutarAsync(idCliente, null, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Null(result.Producto);
        Assert.Null(result.Contratante);
        Assert.Null(result.CoberturasBeneficios);
        Assert.Null(result.ProductoEspecificaciones);
        Assert.Null(result.BienAsegurado);
    }

    [Fact]
    public async Task EjecutarAsync_ConProductoSinVentaYCoberturas_DeberiaIncluirCoberturasBeneficios()
    {
        var producto = new InformacionProductoDto
        {
            Venta = new InformacionVentaDto
            {
                IdVenta = Guid.NewGuid(),
                Coverages = "coberturas.html",
                AssistanceServices = "asistencias.html"
            }
        };
        _mockObtenerFicha
            .Setup(s => s.EjecutarAsync(It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult((producto, (IInformacionContratanteDto?)null, (IInformacionTitularDto?)null, (DatosFacturacionDto?)null)));
        _mockServicioCatalogos
            .Setup(s => s.ObtenerValoresEstadoParaFiltroAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((List<string>?)null);
        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta>());

        var casoDeUso = CrearCasoDeUso(
            _mockObtenerFicha.Object,
            _mockVentaRepositorio.Object,
            _mockInmuebleRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockObtencionDatosAgenciaAsesor.Object,
            _mockServicioCatalogos.Object,
            _mockLoggerEventGrid.Object);

        var result = await casoDeUso.EjecutarAsync(Guid.NewGuid(), null, CancellationToken.None);

        Assert.NotNull(result.CoberturasBeneficios);
        Assert.Equal("coberturas.html", result.CoberturasBeneficios.Coverages);
        Assert.Equal("asistencias.html", result.CoberturasBeneficios.AssistanceServices);
    }

    [Fact]
    public async Task EjecutarAsync_ConProductoSinVenta_DeberiaRetornarProductoEspecificacionesConValorAnual()
    {
        var producto = new InformacionProductoDto
        {
            Venta = new InformacionVentaDto { Tarifa = "120.00" }
        };
        _mockObtenerFicha
            .Setup(s => s.EjecutarAsync(It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult((producto, (IInformacionContratanteDto?)null, (IInformacionTitularDto?)null, (DatosFacturacionDto?)null)));
        _mockServicioCatalogos
            .Setup(s => s.ObtenerValoresEstadoParaFiltroAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((List<string>?)null);
        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta>());

        var casoDeUso = CrearCasoDeUso(
            _mockObtenerFicha.Object,
            _mockVentaRepositorio.Object,
            _mockInmuebleRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockObtencionDatosAgenciaAsesor.Object,
            _mockServicioCatalogos.Object,
            _mockLoggerEventGrid.Object);

        var result = await casoDeUso.EjecutarAsync(Guid.NewGuid(), null, CancellationToken.None);

        Assert.NotNull(result.ProductoEspecificaciones);
        Assert.Equal("120.00", result.ProductoEspecificaciones.ValorAnual);
        Assert.Equal(string.Empty, result.ProductoEspecificaciones.Producto);
        Assert.Equal(string.Empty, result.ProductoEspecificaciones.Plan);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdVentaYVentaEncontrada_DeberiaUsarObtenerPorIdAsync()
    {
        var idCliente = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var venta = new Venta
        {
            IdVentas = idVenta,
            IdClienteTipoTitular = idCliente,
            IdClienteTipoContratante = Guid.NewGuid(),
            IdPlan = 1,
            IdCompania = Guid.NewGuid()
        };
        _mockObtenerFicha
            .Setup(s => s.EjecutarAsync(idCliente, idVenta, It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(FichaNula()));
        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(venta);
        _mockObtencionDatosAgenciaAsesor
            .Setup(s => s.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, null, "MIXTO"));
        _mockInmuebleRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Inmueble?)null);
        _mockServicioCatalogos
            .Setup(s => s.ObtenerPlanesCompletosAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, PlanCompletoInfo>());

        var casoDeUso = CrearCasoDeUso(
            _mockObtenerFicha.Object,
            _mockVentaRepositorio.Object,
            _mockInmuebleRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockObtencionDatosAgenciaAsesor.Object,
            _mockServicioCatalogos.Object,
            _mockLoggerEventGrid.Object);

        var result = await casoDeUso.EjecutarAsync(idCliente, idVenta, CancellationToken.None);

        Assert.NotNull(result);
        _mockVentaRepositorio.Verify(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConVentaConInmuebleYBienAsegurado_DeberiaRetornarBienAseguradoDto()
    {
        var idCliente = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var venta = new Venta
        {
            IdVentas = idVenta,
            IdClienteTipoTitular = idCliente,
            IdClienteTipoContratante = Guid.Empty,
            IdPlan = 1,
            IdCompania = Guid.NewGuid()
        };
        var inmueble = new Inmueble
        {
            IdVentas = idVenta,
            IdCatCiudad = "gye",
            DetalleEstructura = "Madera",
            CallePrincipal = "Av 1",
            NumeroCasa = "100"
        };
        _mockObtenerFicha
            .Setup(s => s.EjecutarAsync(idCliente, idVenta, It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(FichaNula()));
        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(venta);
        _mockObtencionDatosAgenciaAsesor
            .Setup(s => s.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, null, "MIXTO"));
        _mockInmuebleRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(inmueble);
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("ciudades", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoCompleto
            {
                Variables = new List<CatalogoVariable>
                {
                    new() { CodigoVariable = "gye", Descripcion = "Guayaquil", EstaActiva = true }
                }
            });
        _mockServicioCatalogos
            .Setup(s => s.ObtenerPlanesCompletosAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, PlanCompletoInfo>());

        var casoDeUso = CrearCasoDeUso(
            _mockObtenerFicha.Object,
            _mockVentaRepositorio.Object,
            _mockInmuebleRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockObtencionDatosAgenciaAsesor.Object,
            _mockServicioCatalogos.Object,
            _mockLoggerEventGrid.Object);

        var result = await casoDeUso.EjecutarAsync(idCliente, idVenta, CancellationToken.None);

        Assert.NotNull(result.BienAsegurado);
        Assert.Equal("Guayaquil", result.BienAsegurado.Ciudad);
        Assert.Equal("Madera", result.BienAsegurado.Material);
        Assert.Equal("Av 1, 100, S/N", result.BienAsegurado.Direccion);
    }

    #endregion
}
