using System.Reflection;
using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Xunit;
using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;
using Venta = SaludSa.Ventas.Core.Certificado.Entidades.Venta;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerFichaVentaClienteCasoDeUso"/>.
/// </summary>
public class ObtenerFichaVentaClienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentaRepositorio> _venta = new();
    private readonly Mock<IClienteRepositorio> _cliente = new();
    private readonly Mock<IIntervinienteRepositorio> _interviniente = new();
    private readonly Mock<IDocumentoRepositorio> _documento = new();
    private readonly Mock<IObtencionMetodosPagoServicio> _metodosPago = new();
    private readonly Mock<IServicioCatalogos> _catalogos = new();
    private readonly Mock<IServicioUsuarios> _usuarios = new();
    private readonly Mock<IServicioCompania> _compania = new();
    private readonly Mock<ILoggerPort> _logger = new();

    private ObtenerFichaVentaClienteCasoDeUso CrearSut() =>
        new(
            _venta.Object,
            _cliente.Object,
            _interviniente.Object,
            _documento.Object,
            _metodosPago.Object,
            _catalogos.Object,
            _usuarios.Object,
            _compania.Object,
            _logger.Object);

    private static ClienteEntity ClienteConId(Guid idCliente, Guid idInterviniente)
    {
        var c = new ClienteEntity(idInterviniente, new ClienteEntity.ClienteConfiguracion(), "u");
        typeof(ClienteEntity).GetProperty(nameof(ClienteEntity.IdClientes))!.SetValue(c, idCliente);
        return c;
    }

    private static Interviniente IntervinienteBase(Guid idCompania) =>
        new(
            new DatosInterviniente(
                idCompania,
                "CED",
                "1712345678",
                "Juan",
                "Pérez",
                "01",
                "02",
                "Av. Principal"),
            "u");

    #region Constructor

    [Theory]
    [InlineData("ventaRepositorio")]
    [InlineData("clienteRepositorio")]
    [InlineData("intervinienteRepositorio")]
    [InlineData("documentoRepositorio")]
    [InlineData("obtencionMetodosPagoServicio")]
    [InlineData("servicioCatalogos")]
    [InlineData("servicioUsuarios")]
    [InlineData("servicioCompania")]
    [InlineData("loggerEventGrid")]
    public void Constructor_ConDependenciaNull_DeberiaLanzarArgumentNullException(string parametro)
    {
        var v = _venta.Object;
        var cl = _cliente.Object;
        var i = _interviniente.Object;
        var d = _documento.Object;
        var m = _metodosPago.Object;
        var cat = _catalogos.Object;
        var u = _usuarios.Object;
        var co = _compania.Object;
        var log = _logger.Object;

        object?[] args = parametro switch
        {
            "ventaRepositorio" => [null!, cl, i, d, m, cat, u, co, log],
            "clienteRepositorio" => [v, null!, i, d, m, cat, u, co, log],
            "intervinienteRepositorio" => [v, cl, null!, d, m, cat, u, co, log],
            "documentoRepositorio" => [v, cl, i, null!, m, cat, u, co, log],
            "obtencionMetodosPagoServicio" => [v, cl, i, d, null!, cat, u, co, log],
            "servicioCatalogos" => [v, cl, i, d, m, null!, u, co, log],
            "servicioUsuarios" => [v, cl, i, d, m, cat, null!, co, log],
            "servicioCompania" => [v, cl, i, d, m, cat, u, null!, log],
            "loggerEventGrid" => [v, cl, i, d, m, cat, u, co, null!],
            _ => throw new InvalidOperationException(parametro),
        };

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerFichaVentaClienteCasoDeUso(
                (IVentaRepositorio)args[0]!,
                (IClienteRepositorio)args[1]!,
                (IIntervinienteRepositorio)args[2]!,
                (IDocumentoRepositorio)args[3]!,
                (IObtencionMetodosPagoServicio)args[4]!,
                (IServicioCatalogos)args[5]!,
                (IServicioUsuarios)args[6]!,
                (IServicioCompania)args[7]!,
                (ILoggerPort)args[8]!));

        Assert.Equal(parametro, ex.ParamName);
    }

    #endregion

    [Fact]
    public async Task EjecutarAsync_SinVentaEncontrada_DeberiaRetornarTuplaNula()
    {
        _venta.Setup(x => x.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Venta?)null);
        _catalogos
            .Setup(x => x.ObtenerValoresEstadoParaFiltroAsync(It.IsAny<string>(), It.IsAny<string[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string>());
        _venta.Setup(x => x.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta>());

        var sut = CrearSut();
        var idCliente = Guid.NewGuid();

        var r = await sut.EjecutarAsync(idCliente, Guid.NewGuid(), CancellationToken.None);

        Assert.Null(r.Producto);
        Assert.Null(r.Contratante);
        Assert.Null(r.Titular);
        Assert.Null(r.Facturacion);
    }

    [Fact]
    public async Task EjecutarAsync_ContratanteVacio_DeberiaRetornarContratanteNuloPeroProductoOk()
    {
        var idCliente = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var idComp = Guid.NewGuid();
        var venta = new Venta
        {
            IdVentas = idVenta,
            IdClienteTipoContratante = Guid.Empty,
            IdClienteTipoTitular = Guid.Empty,
            IdIntervinienteTipoFacturacion = Guid.Empty,
            IdCompania = idComp,
            IdPlan = 0,
            Monto = 1,
        };

        _venta.Setup(x => x.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>())).ReturnsAsync(venta);
        _catalogos
            .Setup(x => x.ObtenerValoresEstadoParaFiltroAsync(It.IsAny<string>(), It.IsAny<string[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string>());
        _venta.Setup(x => x.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta> { venta });
        _documento.Setup(x => x.ObtenerPorIdVentasAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento>());
        _catalogos.Setup(x => x.ObtenerPlanesCompletosAsync(9L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, PlanCompletoInfo>());
        _usuarios.Setup(x => x.ObtenerInformacionUsuariosAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, (string?, string?, string?)>());
        _metodosPago.Setup(x => x.ObtenerMetodosPagoAsync(It.IsAny<Venta>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPagoCliente>());

        var sut = CrearSut();
        var r = await sut.EjecutarAsync(idCliente, idVenta, CancellationToken.None);

        Assert.NotNull(r.Producto);
        Assert.Null(r.Contratante);
        Assert.Null(r.Titular);
        Assert.Null(r.Facturacion);
    }

    [Fact]
    public async Task EjecutarAsync_IdVentaNoPerteneceCliente_DeberiaBuscarPorConsultarTodos()
    {
        var idCliente = Guid.NewGuid();
        var idOtro = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var idComp = Guid.NewGuid();
        var interv = IntervinienteBase(idComp);
        var clienteOk = ClienteConId(idCliente, interv.IdIntervinientes);

        var ventaAjena = new Venta
        {
            IdVentas = idVenta,
            IdClienteTipoContratante = idOtro,
            IdClienteTipoTitular = idOtro,
            IdIntervinienteTipoFacturacion = interv.IdIntervinientes,
            IdCompania = idComp,
            IdPlan = 0,
            Monto = 10,
        };
        var ventaPropia = new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdClienteTipoContratante = idCliente,
            IdClienteTipoTitular = idCliente,
            IdIntervinienteTipoFacturacion = interv.IdIntervinientes,
            IdCompania = idComp,
            IdPlan = 0,
            Monto = 20,
        };

        _venta.Setup(x => x.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>())).ReturnsAsync(ventaAjena);
        _catalogos
            .Setup(x => x.ObtenerValoresEstadoParaFiltroAsync(It.IsAny<string>(), It.IsAny<string[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { "est" });
        _venta.Setup(x => x.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta> { ventaPropia });
        _documento.Setup(x => x.ObtenerPorIdVentasAsync(ventaPropia.IdVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento>());
        _cliente.Setup(x => x.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>())).ReturnsAsync(clienteOk);
        _interviniente.Setup(x => x.ObtenerPorIdAsync(interv.IdIntervinientes, It.IsAny<CancellationToken>())).ReturnsAsync(interv);
        _catalogos.Setup(x => x.ObtenerPlanesCompletosAsync(9L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, PlanCompletoInfo>());
        _usuarios.Setup(x => x.ObtenerInformacionUsuariosAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, (string?, string?, string?)>());
        _usuarios.Setup(x => x.ObtenerNombreLugarAsync(It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        _catalogos.Setup(x => x.ObtenerCatalogoCompletoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);
        _metodosPago.Setup(x => x.ObtenerMetodosPagoAsync(It.IsAny<Venta>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPagoCliente>());
        _compania.Setup(x => x.ObtenerNombreCompaniaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("Banco"));

        var sut = CrearSut();
        var r = await sut.EjecutarAsync(idCliente, idVenta, CancellationToken.None);

        Assert.NotNull(r.Contratante);
        Assert.Equal("20.00", r.Producto!.Venta.Tarifa);
    }

    [Fact]
    public async Task EjecutarAsync_FlujoCompletoTarjetaPlanCatalogo_DeberiaPoblarFicha()
    {
        var idCliente = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var idComp = Guid.NewGuid();
        var idVendedor = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        var interv = IntervinienteBase(idComp);
        var clienteEnt = ClienteConId(idCliente, interv.IdIntervinientes);

        var venta = new Venta
        {
            IdVentas = idVenta,
            IdClienteTipoContratante = idCliente,
            IdClienteTipoTitular = idCliente,
            IdIntervinienteTipoFacturacion = interv.IdIntervinientes,
            IdCompania = idComp,
            IdPlan = 7,
            IdVendedor = idVendedor,
            IdLugar = idLugar,
            Monto = 100.5m,
            FechaVenta = new DateTime(2024, 6, 2, 0, 0, 0, DateTimeKind.Utc),
            CoberturaHasta = new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Utc),
            CoberturaMesGracia = 15,
            IdCatPeriodo = "ANUAL",
            NumeroPoliza = " 9067543 ",
        };

        var metodo = new MetodoPagoCliente
        {
            InformacionMetodoPago = """{"payload":{"NumeroTarjeta":"4111111111111111"}}""",
            IdCatTipoMetodoPago = "OTRO",
        };

        _venta.Setup(x => x.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>())).ReturnsAsync(venta);
        _documento.Setup(x => x.ObtenerPorIdVentasAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento> { new() { NumeroCertificado = "CERT-99" } });
        _cliente.Setup(x => x.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>())).ReturnsAsync(clienteEnt);
        _interviniente.Setup(x => x.ObtenerPorIdAsync(interv.IdIntervinientes, It.IsAny<CancellationToken>())).ReturnsAsync(interv);
        _metodosPago.Setup(x => x.ObtenerMetodosPagoAsync(venta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPagoCliente> { metodo });
        _metodosPago.Setup(x => x.ExtraerDatosMetodoPagoAsync(metodo, It.IsAny<CancellationToken>()))
            .ReturnsAsync((1L, "VISA", "4111111111111111", (int?)null));
        _metodosPago.Setup(x => x.ResolverDescripcionTipoCuentaAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        _catalogos.Setup(x => x.ObtenerPlanesCompletosAsync(9L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, PlanCompletoInfo>
            {
                [7] = new()
                {
                    PlanId = 7,
                    PlanNombre = "Plan Oro",
                    ProductoNombre = "Salud",
                    GrupoProductoNombre = "Grupo A",
                    Coverages = "https://coberturas",
                    AssistanceServices = "https://asistencia",
                },
            });
        _usuarios.Setup(x => x.ObtenerInformacionUsuariosAsync(
                It.Is<IEnumerable<Guid>>(ids => ids.Contains(idVendedor)),
                idComp,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, (string?, string?, string?)>
            {
                [idVendedor] = ("María Vendedora", null, null),
            });
        _usuarios.Setup(x => x.ObtenerNombreLugarAsync(idLugar, idComp, It.IsAny<CancellationToken>()))
            .ReturnsAsync("Agencia Centro");
        _catalogos.Setup(x => x.ObtenerCatalogoCompletoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);
        _compania.Setup(x => x.ObtenerNombreCompaniaAsync(idComp, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Fallo("x"));

        var sut = CrearSut();
        var (producto, contratante, titular, facturacion) = await sut.EjecutarAsync(idCliente, idVenta, CancellationToken.None);

        Assert.NotNull(producto);
        Assert.Equal("9067543", producto.Venta.Poliza);
        Assert.Equal("CERT-99", producto.Venta.Certificado);
        Assert.Equal("María Vendedora", producto.Vendedor.NombreVendedor);
        Assert.Equal("Agencia Centro", producto.Vendedor.NombreLugar);
        Assert.Equal("https://coberturas", producto.Venta.Coverages);
        Assert.NotNull(contratante);
        Assert.True(contratante.EsTarjeta);
        Assert.Equal("Juan Pérez", contratante.NombresApellidos);
        Assert.NotNull(titular);
        Assert.NotNull(facturacion);
        Assert.Equal("1712345678", facturacion.Identificacion);
    }

    [Fact]
    public async Task EjecutarAsync_IdCatPeriodicidadPago_DeberiaResolverPeriodoDesdeCatalogoPeriodicidades()
    {
        var idCliente = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var idComp = Guid.NewGuid();
        var idDetallePeriodicidad = Guid.Parse("a1b2c3d4-e5f6-4789-a012-3456789abcde");
        var venta = new Venta
        {
            IdVentas = idVenta,
            IdClienteTipoContratante = Guid.Empty,
            IdClienteTipoTitular = Guid.Empty,
            IdIntervinienteTipoFacturacion = Guid.Empty,
            IdCompania = idComp,
            IdPlan = 0,
            Monto = 1,
            IdCatPeriodicidadPago = idDetallePeriodicidad.ToString("D"),
        };

        var catalogoPeriodicidades = new CatalogoCompleto
        {
            Codigo = "PERIODICIDADES",
            Variables =
            [
                new CatalogoVariable
                {
                    IdCatalogoDetalles = idDetallePeriodicidad,
                    CodigoVariable = "MENSUAL",
                    Descripcion = "Mensual",
                    EstaActiva = true,
                },
            ],
        };

        _venta.Setup(x => x.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>())).ReturnsAsync(venta);
        _catalogos
            .Setup(x => x.ObtenerValoresEstadoParaFiltroAsync(It.IsAny<string>(), It.IsAny<string[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string>());
        _venta.Setup(x => x.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta> { venta });
        _documento.Setup(x => x.ObtenerPorIdVentasAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento>());
        _catalogos.Setup(x => x.ObtenerPlanesCompletosAsync(9L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, PlanCompletoInfo>());
        _catalogos
            .Setup(x => x.ObtenerCatalogoCompletoAsync("PERIODICIDADES", It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogoPeriodicidades);
        _usuarios.Setup(x => x.ObtenerInformacionUsuariosAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, (string?, string?, string?)>());
        _metodosPago.Setup(x => x.ObtenerMetodosPagoAsync(It.IsAny<Venta>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPagoCliente>());

        var sut = CrearSut();
        var r = await sut.EjecutarAsync(idCliente, idVenta, CancellationToken.None);

        Assert.NotNull(r.Producto);
        Assert.Equal("Mensual", r.Producto.Venta.Periodo);
    }

    [Fact]
    public async Task EjecutarAsync_MetodoCuentaConTipoNumerico_DeberiaResolverDescripcion()
    {
        var idCliente = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var idComp = Guid.NewGuid();
        var interv = IntervinienteBase(idComp);
        var clienteEnt = ClienteConId(idCliente, interv.IdIntervinientes);

        var venta = new Venta
        {
            IdVentas = idVenta,
            IdClienteTipoContratante = idCliente,
            IdClienteTipoTitular = idCliente,
            IdIntervinienteTipoFacturacion = interv.IdIntervinientes,
            IdCompania = idComp,
            IdPlan = 0,
            Monto = 1,
        };

        var metodo = new MetodoPagoCliente
        {
            InformacionMetodoPago = """{"payload":{"NumeroCuenta":"1234567890123","TipoCuenta":"13"}}""",
            IdCatTipoMetodoPago = "X",
        };

        _venta.Setup(x => x.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>())).ReturnsAsync(venta);
        _documento.Setup(x => x.ObtenerPorIdVentasAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento>());
        _cliente.Setup(x => x.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>())).ReturnsAsync(clienteEnt);
        _interviniente.Setup(x => x.ObtenerPorIdAsync(interv.IdIntervinientes, It.IsAny<CancellationToken>())).ReturnsAsync(interv);
        _metodosPago.Setup(x => x.ObtenerMetodosPagoAsync(venta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPagoCliente> { metodo });
        _metodosPago.Setup(x => x.ExtraerDatosMetodoPagoAsync(metodo, It.IsAny<CancellationToken>()))
            .ReturnsAsync((2L, (string?)null, "1234567890123", (int?)null));
        _metodosPago.Setup(x => x.ResolverDescripcionTipoCuentaAsync("13", It.IsAny<CancellationToken>()))
            .ReturnsAsync("AHORROS");
        _catalogos.Setup(x => x.ObtenerPlanesCompletosAsync(9L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, PlanCompletoInfo>());
        _usuarios.Setup(x => x.ObtenerInformacionUsuariosAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, (string?, string?, string?)>());
        _catalogos.Setup(x => x.ObtenerCatalogoCompletoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);
        _compania.Setup(x => x.ObtenerNombreCompaniaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("Banco Demo"));

        var sut = CrearSut();
        var (_, contratante, _, _) = await sut.EjecutarAsync(idCliente, idVenta, CancellationToken.None);

        Assert.NotNull(contratante);
        Assert.True(contratante.EsNumeroCuenta);
        Assert.Equal("AHORROS", contratante.TipoCuenta);
    }

    [Fact]
    public async Task EjecutarAsync_ObtenerPlanesCompletosFalla_DeberiaRegistrarErrorYContinuar()
    {
        var idCliente = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var idComp = Guid.NewGuid();
        var interv = IntervinienteBase(idComp);
        var clienteEnt = ClienteConId(idCliente, interv.IdIntervinientes);

        var venta = new Venta
        {
            IdVentas = idVenta,
            IdClienteTipoContratante = idCliente,
            IdClienteTipoTitular = idCliente,
            IdIntervinienteTipoFacturacion = interv.IdIntervinientes,
            IdCompania = idComp,
            IdPlan = 99,
            Monto = 1,
        };

        _venta.Setup(x => x.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>())).ReturnsAsync(venta);
        _documento.Setup(x => x.ObtenerPorIdVentasAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento>());
        _cliente.Setup(x => x.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>())).ReturnsAsync(clienteEnt);
        _interviniente.Setup(x => x.ObtenerPorIdAsync(interv.IdIntervinientes, It.IsAny<CancellationToken>())).ReturnsAsync(interv);
        _metodosPago.Setup(x => x.ObtenerMetodosPagoAsync(It.IsAny<Venta>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPagoCliente>());
        _catalogos.Setup(x => x.ObtenerPlanesCompletosAsync(9L, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("catálogo caído"));
        _usuarios.Setup(x => x.ObtenerInformacionUsuariosAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, (string?, string?, string?)>());
        _catalogos.Setup(x => x.ObtenerCatalogoCompletoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);
        _compania.Setup(x => x.ObtenerNombreCompaniaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("B"));

        var sut = CrearSut();
        var r = await sut.EjecutarAsync(idCliente, idVenta, CancellationToken.None);

        Assert.NotNull(r.Producto);
        Assert.Null(r.Producto!.Venta.Coverages);
        _logger.Verify(
            x => x.Error(
                It.Is<string>(s => s.Contains("plan", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>?>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_TitularDistintoContratante_DeberiaCopiarPagoSoloSiMismoCliente()
    {
        var idContratante = Guid.NewGuid();
        var idTitular = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var idComp = Guid.NewGuid();
        var intervC = IntervinienteBase(idComp);
        var intervT = new Interviniente(
            new DatosInterviniente(idComp, "CED", "999", "Otros", "Nombres", "P", "C", "Dir2"),
            "u");

        var clienteC = ClienteConId(idContratante, intervC.IdIntervinientes);
        var clienteT = ClienteConId(idTitular, intervT.IdIntervinientes);

        var venta = new Venta
        {
            IdVentas = idVenta,
            IdClienteTipoContratante = idContratante,
            IdClienteTipoTitular = idTitular,
            IdIntervinienteTipoFacturacion = intervC.IdIntervinientes,
            IdCompania = idComp,
            IdPlan = 0,
            Monto = 1,
        };

        _venta.Setup(x => x.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>())).ReturnsAsync(venta);
        _documento.Setup(x => x.ObtenerPorIdVentasAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento>());
        _cliente.Setup(x => x.ObtenerPorIdAsync(idContratante, It.IsAny<CancellationToken>())).ReturnsAsync(clienteC);
        _cliente.Setup(x => x.ObtenerPorIdAsync(idTitular, It.IsAny<CancellationToken>())).ReturnsAsync(clienteT);
        _interviniente.Setup(x => x.ObtenerPorIdAsync(intervC.IdIntervinientes, It.IsAny<CancellationToken>())).ReturnsAsync(intervC);
        _interviniente.Setup(x => x.ObtenerPorIdAsync(intervT.IdIntervinientes, It.IsAny<CancellationToken>())).ReturnsAsync(intervT);
        _metodosPago.Setup(x => x.ObtenerMetodosPagoAsync(It.IsAny<Venta>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPagoCliente>());
        _catalogos.Setup(x => x.ObtenerPlanesCompletosAsync(9L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, PlanCompletoInfo>());
        _usuarios.Setup(x => x.ObtenerInformacionUsuariosAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, (string?, string?, string?)>());
        _catalogos.Setup(x => x.ObtenerCatalogoCompletoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);
        _compania.Setup(x => x.ObtenerNombreCompaniaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("B"));

        var sut = CrearSut();
        var (_, _, titular, _) = await sut.EjecutarAsync(idContratante, idVenta, CancellationToken.None);

        Assert.NotNull(titular);
        Assert.Equal(string.Empty, titular.NumeroCuentaEnmascarado);
        Assert.Equal("Otros Nombres", titular.NombresApellidos);
    }

    [Fact]
    public async Task EjecutarAsync_FacturacionUsaTelefonoSiCelularVacio()
    {
        var idCliente = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var idComp = Guid.NewGuid();
        var intervContr = IntervinienteBase(idComp);
        var intervFact = new Interviniente(
            new DatosInterviniente(
                idComp,
                "RUC",
                "123",
                null,
                null,
                null,
                null,
                "DirFact",
                RazonSocial: "Empresa SA",
                Telefono: "022334455",
                Celular: null,
                CorreoElectronico: "f@mail.com"),
            "u");

        var clienteEnt = ClienteConId(idCliente, intervContr.IdIntervinientes);

        var venta = new Venta
        {
            IdVentas = idVenta,
            IdClienteTipoContratante = idCliente,
            IdClienteTipoTitular = idCliente,
            IdIntervinienteTipoFacturacion = intervFact.IdIntervinientes,
            IdCompania = idComp,
            IdPlan = 0,
            Monto = 1,
        };

        _venta.Setup(x => x.ObtenerPorIdAsync(idVenta, It.IsAny<CancellationToken>())).ReturnsAsync(venta);
        _documento.Setup(x => x.ObtenerPorIdVentasAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento>());
        _cliente.Setup(x => x.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>())).ReturnsAsync(clienteEnt);
        _interviniente.Setup(x => x.ObtenerPorIdAsync(intervContr.IdIntervinientes, It.IsAny<CancellationToken>())).ReturnsAsync(intervContr);
        _interviniente.Setup(x => x.ObtenerPorIdAsync(intervFact.IdIntervinientes, It.IsAny<CancellationToken>())).ReturnsAsync(intervFact);
        _metodosPago.Setup(x => x.ObtenerMetodosPagoAsync(It.IsAny<Venta>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPagoCliente>());
        _catalogos.Setup(x => x.ObtenerPlanesCompletosAsync(9L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, PlanCompletoInfo>());
        _usuarios.Setup(x => x.ObtenerInformacionUsuariosAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, (string?, string?, string?)>());
        _catalogos.Setup(x => x.ObtenerCatalogoCompletoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);
        _compania.Setup(x => x.ObtenerNombreCompaniaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("B"));

        var sut = CrearSut();
        var (_, _, _, fact) = await sut.EjecutarAsync(idCliente, idVenta, CancellationToken.None);

        Assert.NotNull(fact);
        Assert.Equal("022334455", fact.Telefono);
        Assert.Equal("Empresa SA", fact.NombresApellidos);
    }
}
