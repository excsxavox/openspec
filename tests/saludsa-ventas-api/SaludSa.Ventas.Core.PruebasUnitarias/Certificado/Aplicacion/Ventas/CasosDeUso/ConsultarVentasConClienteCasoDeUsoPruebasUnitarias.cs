using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using EntidadesCliente = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarVentasConClienteCasoDeUso.
/// </summary>
public class ConsultarVentasConClienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentaRepositorio> _mockVentaRepositorio;
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<IMetodoPagoClienteRepositorio> _mockMetodoPagoClienteRepositorio;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<IServicioUsuarios> _mockServicioUsuarios;
    private readonly Mock<IParametrizacionIncentivoRepositorio> _mockParametrizacionIncentivoRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly IConsultaVentasConClienteServiciosExternos _serviciosExternosPorDefecto;

    public ConsultarVentasConClienteCasoDeUsoPruebasUnitarias()
    {
        _mockVentaRepositorio = new Mock<IVentaRepositorio>();
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockMetodoPagoClienteRepositorio = new Mock<IMetodoPagoClienteRepositorio>();
        _mockMetodoPagoClienteRepositorio
            .Setup(r => r.ObtenerIdCatTipoMetodoPagoPorIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, string>());
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockServicioUsuarios = new Mock<IServicioUsuarios>();
        _mockParametrizacionIncentivoRepositorio = new Mock<IParametrizacionIncentivoRepositorio>();
        _mockParametrizacionIncentivoRepositorio
            .Setup(r => r.ObtenerParametrosPorCodigoIncentivoAsync(
                It.IsAny<string>(),
                It.IsAny<Guid?>(),
                It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ParametroIncentivoDto>());
        _mockVentaRepositorio
            .Setup(r => r.ObtenerPrimeraCuotaPorContratosAffinityAsync(
                It.IsAny<IReadOnlyCollection<long>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<long, PrimeraCuotaPorContratoAffinityLectura>());
        _mockVentaRepositorio
            .Setup(r => r.ObtenerIdsVentasConCodigoDigitalizacionAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid>());
        _mockLogger = new Mock<ILoggerPort>();
        var mockServiciosExternos = new Mock<IConsultaVentasConClienteServiciosExternos>();
        mockServiciosExternos.Setup(x => x.Catalogos).Returns(_mockServicioCatalogos.Object);
        mockServiciosExternos.Setup(x => x.Usuarios).Returns(_mockServicioUsuarios.Object);
        _serviciosExternosPorDefecto = mockServiciosExternos.Object;
    }

    private ConsultarVentasConClienteCasoDeUso CrearCasoDeUso(
        IVentaRepositorio ventaRepositorio,
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        IMetodoPagoClienteRepositorio metodoPagoClienteRepositorio,
        IConsultaVentasConClienteServiciosExternos serviciosExternos,
        IParametrizacionIncentivoRepositorio parametrizacionIncentivoRepositorio,
        ILoggerPort logger)
    {
        return new ConsultarVentasConClienteCasoDeUso(
            ventaRepositorio,
            clienteRepositorio,
            intervinienteRepositorio,
            metodoPagoClienteRepositorio,
            serviciosExternos,
            parametrizacionIncentivoRepositorio,
            logger);
    }

    [Fact]
    public void Constructor_ConVentaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(
                null!,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                _mockMetodoPagoClienteRepositorio.Object,
                _serviciosExternosPorDefecto,
                _mockParametrizacionIncentivoRepositorio.Object,
                _mockLogger.Object));

        Assert.Equal("ventaRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(
                _mockVentaRepositorio.Object,
                null!,
                _mockIntervinienteRepositorio.Object,
                _mockMetodoPagoClienteRepositorio.Object,
                _serviciosExternosPorDefecto,
                _mockParametrizacionIncentivoRepositorio.Object,
                _mockLogger.Object));

        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConIntervinienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(
                _mockVentaRepositorio.Object,
                _mockClienteRepositorio.Object,
                null!,
                _mockMetodoPagoClienteRepositorio.Object,
                _serviciosExternosPorDefecto,
                _mockParametrizacionIncentivoRepositorio.Object,
                _mockLogger.Object));

        Assert.Equal("intervinienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConMetodoPagoClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(
                _mockVentaRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                null!,
                _serviciosExternosPorDefecto,
                _mockParametrizacionIncentivoRepositorio.Object,
                _mockLogger.Object));

        Assert.Equal("metodoPagoClienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServiciosExternosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(
                _mockVentaRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                _mockMetodoPagoClienteRepositorio.Object,
                null!,
                _mockParametrizacionIncentivoRepositorio.Object,
                _mockLogger.Object));

        Assert.Equal("serviciosExternos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCatalogosEnServiciosExternosNull_DeberiaLanzarArgumentNullException()
    {
        var mockServiciosExternos = new Mock<IConsultaVentasConClienteServiciosExternos>();
        mockServiciosExternos.Setup(x => x.Catalogos).Returns((IServicioCatalogos)null!);
        mockServiciosExternos.Setup(x => x.Usuarios).Returns(_mockServicioUsuarios.Object);

        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(
                _mockVentaRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                _mockMetodoPagoClienteRepositorio.Object,
                mockServiciosExternos.Object,
                _mockParametrizacionIncentivoRepositorio.Object,
                _mockLogger.Object));

        Assert.Equal("serviciosExternos.Catalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConUsuariosEnServiciosExternosNull_DeberiaLanzarArgumentNullException()
    {
        var mockServiciosExternos = new Mock<IConsultaVentasConClienteServiciosExternos>();
        mockServiciosExternos.Setup(x => x.Catalogos).Returns(_mockServicioCatalogos.Object);
        mockServiciosExternos.Setup(x => x.Usuarios).Returns((IServicioUsuarios)null!);

        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(
                _mockVentaRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                _mockMetodoPagoClienteRepositorio.Object,
                mockServiciosExternos.Object,
                _mockParametrizacionIncentivoRepositorio.Object,
                _mockLogger.Object));

        Assert.Equal("serviciosExternos.Usuarios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrizacionIncentivoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(
                _mockVentaRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                _mockMetodoPagoClienteRepositorio.Object,
                _serviciosExternosPorDefecto,
                null!,
                _mockLogger.Object));

        Assert.Equal("parametrizacionIncentivoRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(
                _mockVentaRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                _mockMetodoPagoClienteRepositorio.Object,
                _serviciosExternosPorDefecto,
                _mockParametrizacionIncentivoRepositorio.Object,
                null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConRequestFiltrosClienteSinFiltrosClienteYVentasVacias_DeberiaRetornarRespuestaPaginadaConCeroRegistros()
    {
        var idCompania = Guid.NewGuid();
        var request = new ConsultarVentasConFiltrosClienteRequest(
            IdCompania: idCompania,
            Pagina: 1,
            TamanoPagina: 10);

        _mockVentaRepositorio
            .Setup(r => r.ConsultarAsync(
                It.IsAny<ConsultarVentasFiltros>(),
                1,
                10,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Venta>(), 0));

        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockMetodoPagoClienteRepositorio.Object,
            _serviciosExternosPorDefecto,
            _mockParametrizacionIncentivoRepositorio.Object,
            _mockLogger.Object);

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.True(resultado.EsPaginada);
        Assert.Empty(resultado.Datos);
        Assert.Equal(0, resultado.TotalRegistros);
        Assert.Equal(1, resultado.Pagina);
        Assert.Equal(10, resultado.TamanoPagina);
    }

    [Fact]
    public async Task EjecutarAsync_ConRequestFiltrosClienteConNumeroIdentificacionYClientesNoEncontrados_DeberiaRetornarRespuestaVacia()
    {
        var idCompania = Guid.NewGuid();
        var request = new ConsultarVentasConFiltrosClienteRequest(
            IdCompania: idCompania,
            NumeroIdentificacion: "1234567890",
            Pagina: 1,
            TamanoPagina: 10);

        _mockClienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<EntidadesCliente.Cliente>());

        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockMetodoPagoClienteRepositorio.Object,
            _serviciosExternosPorDefecto,
            _mockParametrizacionIncentivoRepositorio.Object,
            _mockLogger.Object);

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Datos);
        Assert.Equal(0, resultado.TotalRegistros);
        _mockVentaRepositorio.Verify(
            r => r.ConsultarAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConConsultarVentasRequestPaginadoYVentasVacias_DeberiaRetornarRespuestaPaginadaConCeroRegistros()
    {
        var idCompania = Guid.NewGuid();
        var request = new ConsultarVentasRequest(IdCompania: idCompania);

        _mockVentaRepositorio
            .Setup(r => r.ConsultarAsync(
                It.IsAny<ConsultarVentasFiltros>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Venta>(), 0));

        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockMetodoPagoClienteRepositorio.Object,
            _serviciosExternosPorDefecto,
            _mockParametrizacionIncentivoRepositorio.Object,
            _mockLogger.Object);

        var resultado = await casoDeUso.EjecutarAsync(request, idCompania, 1, 10);

        Assert.NotNull(resultado);
        Assert.True(resultado.EsPaginada);
        Assert.Empty(resultado.Datos);
        Assert.Equal(0, resultado.TotalRegistros);
    }

    [Fact]
    public async Task EjecutarAsync_ConConsultarVentasRequestSinPaginacionYVentasVacias_DeberiaRetornarRespuestaSinPaginacion()
    {
        var idCompania = Guid.NewGuid();
        var request = new ConsultarVentasRequest(IdCompania: idCompania);

        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarVentasFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta>());

        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockMetodoPagoClienteRepositorio.Object,
            _serviciosExternosPorDefecto,
            _mockParametrizacionIncentivoRepositorio.Object,
            _mockLogger.Object);

        var resultado = await casoDeUso.EjecutarAsync(request, idCompania, null, null);

        Assert.NotNull(resultado);
        Assert.False(resultado.EsPaginada);
        Assert.Empty(resultado.Datos);
        Assert.Null(resultado.Pagina);
        Assert.Null(resultado.TamanoPagina);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaLanzarErrorOperacionConCausa()
    {
        var idCompania = Guid.NewGuid();
        var request = new ConsultarVentasRequest(IdCompania: idCompania);

        _mockVentaRepositorio
            .Setup(r => r.ConsultarAsync(
                It.IsAny<ConsultarVentasFiltros>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de repositorio"));

        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockMetodoPagoClienteRepositorio.Object,
            _serviciosExternosPorDefecto,
            _mockParametrizacionIncentivoRepositorio.Object,
            _mockLogger.Object);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            casoDeUso.EjecutarAsync(request, idCompania, 1, 10));

        Assert.Equal("Error al consultar ventas con cliente", ex.Message);
        var interna = Assert.IsType<InvalidOperationException>(ex.InnerException);
        Assert.Equal("Error de repositorio", interna.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConConsultarVentasRequestPaginadoYUnaVenta_DeberiaRetornarRespuestaConVentaMapeada()
    {
        var idCompania = Guid.NewGuid();
        var idCliente = Guid.NewGuid();
        var idVendedor = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var request = new ConsultarVentasRequest(IdCompania: idCompania);

        var venta = new Venta
        {
            IdVentas = idVenta,
            IdCompania = idCompania,
            IdClienteTipoTitular = idCliente,
            IdVendedor = idVendedor,
            IdProducto = 1,
            IdGrupoProducto = 1,
            IdPlan = 1,
            IdCatEstado = "COMPLETADO",
            IdJerarquiaZona = Guid.Empty,
            IdLugar = Guid.Empty,
            FechaVenta = DateTime.UtcNow
        };

        _mockVentaRepositorio
            .Setup(r => r.ConsultarAsync(
                It.IsAny<ConsultarVentasFiltros>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Venta> { venta }, 1));

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdsConIntervinienteAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<EntidadesCliente.Cliente>());

        _mockServicioUsuarios
            .Setup(s => s.ObtenerIdAffinityPorCompaniaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((9, true, (Guid?)null));

        _mockServicioUsuarios
            .Setup(s => s.ObtenerInformacionUsuariosAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)>());

        var planesDict = new Dictionary<int, PlanCompletoInfo>
        {
            [1] = new PlanCompletoInfo
            {
                PlanId = 1,
                PlanNombre = "Plan Test",
                ProductoId = 1,
                ProductoNombre = "Producto Test",
                GrupoProductoId = 1,
                GrupoProductoNombre = "Grupo Test"
            }
        };
        _mockServicioCatalogos
            .Setup(s => s.ObtenerPlanesCompletosAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(planesDict);

        _mockServicioCatalogos
            .Setup(s => s.ObtenerNombresZonificacionAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<long>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new Dictionary<Guid, string>(), new Dictionary<Guid, string>()));

        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockMetodoPagoClienteRepositorio.Object,
            _serviciosExternosPorDefecto,
            _mockParametrizacionIncentivoRepositorio.Object,
            _mockLogger.Object);

        var resultado = await casoDeUso.EjecutarAsync(request, idCompania, 1, 10);

        Assert.NotNull(resultado);
        Assert.True(resultado.EsPaginada);
        var dtoUnico = Assert.Single(resultado.Datos);
        Assert.Equal(1, resultado.TotalRegistros);
        Assert.Equal(idVenta, dtoUnico.IdVentas);
        Assert.Equal(idCliente, dtoUnico.IdCliente);
        Assert.Equal("COMPLETADO", dtoUnico.IdCatEstado);
    }

    /// <summary>
    /// Cubre el flujo cuando se usan filtros por cliente (NumeroIdentificacion) y se encuentran clientes:
    /// no se retorna respuesta vacía y se consultan ventas con IdsClientes.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConRequestFiltrosClienteConNumeroIdentificacionYClientesEncontrados_DeberiaConsultarVentasConIdsClientes()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var cliente = new EntidadesCliente.Cliente(
            idInterviniente,
            new EntidadesCliente.Cliente.ClienteConfiguracion(),
            "test");
        var request = new ConsultarVentasConFiltrosClienteRequest(
            IdCompania: idCompania,
            NumeroIdentificacion: "1234567890",
            Pagina: 1,
            TamanoPagina: 10);

        _mockClienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<EntidadesCliente.Cliente> { cliente });

        _mockVentaRepositorio
            .Setup(r => r.ConsultarAsync(
                It.IsAny<ConsultarVentasFiltros>(),
                1,
                10,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Venta>(), 0));

        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockMetodoPagoClienteRepositorio.Object,
            _serviciosExternosPorDefecto,
            _mockParametrizacionIncentivoRepositorio.Object,
            _mockLogger.Object);

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Datos);
        Assert.Equal(0, resultado.TotalRegistros);
        _mockVentaRepositorio.Verify(
            r => r.ConsultarAsync(
                It.Is<ConsultarVentasFiltros>(f => f.IdsClientes != null && f.IdsClientes.Contains(cliente.IdClientes)),
                1,
                10,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Cubre el flujo con NombreCliente y clientes encontrados (misma rama que NumeroIdentificacion).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConRequestFiltrosClienteConNombreClienteYClientesEncontrados_DeberiaConsultarVentasConIdsClientes()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var cliente = new EntidadesCliente.Cliente(
            idInterviniente,
            new EntidadesCliente.Cliente.ClienteConfiguracion(),
            "test");
        var request = new ConsultarVentasConFiltrosClienteRequest(
            IdCompania: idCompania,
            NombreCliente: "Juan Pérez",
            Pagina: 1,
            TamanoPagina: 5);

        _mockClienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<EntidadesCliente.Cliente> { cliente });

        _mockVentaRepositorio
            .Setup(r => r.ConsultarAsync(
                It.IsAny<ConsultarVentasFiltros>(),
                1,
                5,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Venta>(), 0));

        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockMetodoPagoClienteRepositorio.Object,
            _serviciosExternosPorDefecto,
            _mockParametrizacionIncentivoRepositorio.Object,
            _mockLogger.Object);

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(0, resultado.TotalRegistros);
        _mockVentaRepositorio.Verify(
            r => r.ConsultarAsync(
                It.Is<ConsultarVentasFiltros>(f => f.IdsClientes != null && f.IdsClientes.Any()),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Cubre DeterminarEstadoFiltro: consulta por IdCliente sin IdCatEstado debe usar "COMPLETADO".
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConConsultarVentasRequestIdClienteSinIdCatEstado_DeberiaUsarEstadoCompletado()
    {
        var idCompania = Guid.NewGuid();
        var idCliente = Guid.NewGuid();
        var request = new ConsultarVentasRequest(
            IdCompania: idCompania,
            IdCliente: idCliente,
            IdCatEstado: null);

        _mockVentaRepositorio
            .Setup(r => r.ConsultarAsync(
                It.Is<ConsultarVentasFiltros>(f => f.IdCatEstado == "COMPLETADO"),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Venta>(), 0));

        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockMetodoPagoClienteRepositorio.Object,
            _serviciosExternosPorDefecto,
            _mockParametrizacionIncentivoRepositorio.Object,
            _mockLogger.Object);

        var resultado = await casoDeUso.EjecutarAsync(request, idCompania, 1, 10);

        Assert.NotNull(resultado);
        Assert.Equal(0, resultado.TotalRegistros);
    }

    /// <summary>
    /// Cubre DeterminarEstadoFiltro: cuando NoForzarEstadoCompletadoPorDefecto es true y hay IdsClientes,
    /// no debe aplicarse "COMPLETADO" como estado por defecto (caso digitalización).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConConsultarVentasRequestIdsClientesYNoForzarEstadoCompletado_NoDeberiaUsarEstadoCompletado()
    {
        var idCompania = Guid.NewGuid();
        var idCliente = Guid.NewGuid();
        var request = new ConsultarVentasRequest(
            IdCompania: idCompania,
            IdsClientes: new[] { idCliente },
            IdCatEstado: null,
            NoForzarEstadoCompletadoPorDefecto: true);

        _mockVentaRepositorio
            .Setup(r => r.ConsultarAsync(
                It.IsAny<ConsultarVentasFiltros>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Venta>(), 0));

        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockMetodoPagoClienteRepositorio.Object,
            _serviciosExternosPorDefecto,
            _mockParametrizacionIncentivoRepositorio.Object,
            _mockLogger.Object);

        await casoDeUso.EjecutarAsync(request, idCompania, 1, 10);

        _mockVentaRepositorio.Verify(
            r => r.ConsultarAsync(
                It.Is<ConsultarVentasFiltros>(f => f.IdCatEstado == null),
                1,
                10,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
