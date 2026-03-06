using System.Reflection;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using ClienteEntidad = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;
using Venta = SaludSa.Ventas.Core.Certificado.Entidades.Venta;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarClientesListadoCasoDeUso.
/// </summary>
public class ConsultarClientesListadoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IVentaRepositorio> _mockVentaRepositorio;
    private readonly Mock<IServicioUsuarios> _mockServicioUsuarios;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<IServicioCompania> _mockServicioCompania;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarClientesListadoCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa los mocks y el caso de uso para cada prueba
    /// </summary>
    public ConsultarClientesListadoCasoDeUsoPruebasUnitarias()
    {
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockVentaRepositorio = new Mock<IVentaRepositorio>();
        _mockServicioUsuarios = new Mock<IServicioUsuarios>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockServicioCompania = new Mock<IServicioCompania>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockServicioCatalogos
            .Setup(s => s.ObtenerValoresEstadoParaFiltroAsync("ESTADO", It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { "COMPLETADO" });
        _casoDeUso = new ConsultarClientesListadoCasoDeUso(
            _mockClienteRepositorio.Object,
            _mockVentaRepositorio.Object,
            _mockServicioUsuarios.Object,
            _mockServicioCatalogos.Object,
            _mockServicioCompania.Object,
            new MemoryCache(new MemoryCacheOptions()),
            _mockLogger.Object);
    }

    #region Constructor

    /// <summary>
    /// Verifica que el constructor lance excepción cuando clienteRepositorio es null
    /// </summary>
    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarClientesListadoCasoDeUso(
                null!,
                _mockVentaRepositorio.Object,
                _mockServicioUsuarios.Object,
                _mockServicioCatalogos.Object,
                _mockServicioCompania.Object,
                new MemoryCache(new MemoryCacheOptions()),
                _mockLogger.Object));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    /// <summary>
    /// Verifica que el constructor lance excepción cuando ventaRepositorio es null
    /// </summary>
    [Fact]
    public void Constructor_ConVentaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarClientesListadoCasoDeUso(
                _mockClienteRepositorio.Object,
                null!,
                _mockServicioUsuarios.Object,
                _mockServicioCatalogos.Object,
                _mockServicioCompania.Object,
                new MemoryCache(new MemoryCacheOptions()),
                _mockLogger.Object));
        Assert.Equal("ventaRepositorio", ex.ParamName);
    }

    /// <summary>
    /// Verifica que el constructor lance excepción cuando servicioCatalogos es null
    /// </summary>
    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarClientesListadoCasoDeUso(
                _mockClienteRepositorio.Object,
                _mockVentaRepositorio.Object,
                _mockServicioUsuarios.Object,
                null!,
                _mockServicioCompania.Object,
                new MemoryCache(new MemoryCacheOptions()),
                _mockLogger.Object));
        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    /// <summary>
    /// Verifica que el constructor lance excepción cuando loggerEventGrid es null
    /// </summary>
    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarClientesListadoCasoDeUso(
                _mockClienteRepositorio.Object,
                _mockVentaRepositorio.Object,
                _mockServicioUsuarios.Object,
                _mockServicioCatalogos.Object,
                _mockServicioCompania.Object,
                new MemoryCache(new MemoryCacheOptions()),
                null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    /// <summary>
    /// Verifica que el constructor lance excepción cuando cache es null
    /// </summary>
    [Fact]
    public void Constructor_ConCacheNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarClientesListadoCasoDeUso(
                _mockClienteRepositorio.Object,
                _mockVentaRepositorio.Object,
                _mockServicioUsuarios.Object,
                _mockServicioCatalogos.Object,
                _mockServicioCompania.Object,
                null!,
                _mockLogger.Object));
        Assert.Equal("cache", ex.ParamName);
    }

    #endregion

    #region EjecutarAsync - Lista vacía

    /// <summary>
    /// Verifica que retorne lista vacía cuando no hay clientes
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinClientes_DeberiaRetornarListaVacia()
    {
        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };

        _mockClienteRepositorio
            .Setup(r => r.ConsultarIdsClientesParaListadoDesdeIntervinientesAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Guid>(), 0));

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Clientes);
        Assert.Equal(0, resultado.TotalRegistros);
    }

    #endregion

    #region EjecutarAsync - Clientes sin interviniente

    /// <summary>
    /// Verifica que filtre clientes sin interviniente asociado
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConClientesSinInterviniente_DeberiaFiltrarlos()
    {
        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };
        var idInterviniente = Guid.NewGuid();
        var clienteSinInterviniente = CrearCliente(Guid.NewGuid(), idInterviniente, interviniente: null);

        _mockClienteRepositorio
            .Setup(r => r.ConsultarIdsClientesParaListadoDesdeIntervinientesAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Guid> { clienteSinInterviniente.IdClientes }, 1));
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdsConIntervinienteAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ClienteEntidad> { clienteSinInterviniente });

        _mockVentaRepositorio
            .Setup(r => r.ObtenerVentasRolMinimoParaClientesAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VentaRolMinimo>());

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Clientes);
    }

    #endregion

    #region EjecutarAsync - Paginación

    /// <summary>
    /// Verifica que use paginación cuando se proporcionan Pagina y TamanoPagina
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaUsarPaginacion()
    {
        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 2, TamanoPagina = 5 };

        _mockClienteRepositorio
            .Setup(r => r.ConsultarIdsClientesParaListadoDesdeIntervinientesAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Guid>(), 0));

        await _casoDeUso.EjecutarAsync(request);

        _mockClienteRepositorio.Verify(
            r => r.ConsultarIdsClientesParaListadoDesdeIntervinientesAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                2,
                5,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Verifica que use página 1 y tamaño 1000 cuando no se proporciona paginación
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaUsarTodos()
    {
        var request = new ConsultarClientesListadoRequest { Busqueda = "test" };

        _mockClienteRepositorio
            .Setup(r => r.ConsultarIdsClientesParaListadoDesdeIntervinientesAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Guid>(), 0));

        await _casoDeUso.EjecutarAsync(request);

        _mockClienteRepositorio.Verify(
            r => r.ConsultarIdsClientesParaListadoDesdeIntervinientesAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                1,
                1000,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region EjecutarAsync - Filtros

    /// <summary>
    /// Verifica que filtre por nombre cuando se proporciona búsqueda
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConBusqueda_DeberiaFiltrarPorNombre()
    {
        var idCompania = Guid.NewGuid();
        var intervinienteCoincide = CrearInterviniente(
            Guid.NewGuid(), idCompania, "CEDULA", "1234567890", "Carlos", "López");
        var clienteCoincide = CrearCliente(Guid.NewGuid(), intervinienteCoincide.IdIntervinientes, intervinienteCoincide);

        var intervinienteNoCoincide = CrearInterviniente(
            Guid.NewGuid(), idCompania, "CEDULA", "9876543210", "María", "García");
        var clienteNoCoincide = CrearCliente(Guid.NewGuid(), intervinienteNoCoincide.IdIntervinientes, intervinienteNoCoincide);

        var request = new ConsultarClientesListadoRequest
        {
            Pagina = 1,
            TamanoPagina = 10,
            Busqueda = "Carlos"
        };

        // Configurar mock específico para el filtro de búsqueda "Carlos"
        _mockClienteRepositorio
            .Setup(r => r.ConsultarIdsClientesParaListadoDesdeIntervinientesAsync(
                It.Is<ConsultarClientesFiltros>(f => f.Busqueda == "Carlos" && !f.IdCompania.HasValue),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Guid> { clienteCoincide.IdClientes }, 1));
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdsConIntervinienteAsync(
                It.Is<IEnumerable<Guid>>(ids => ids.SequenceEqual(new[] { clienteCoincide.IdClientes })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ClienteEntidad> { clienteCoincide });

        _mockVentaRepositorio
            .Setup(r => r.ObtenerVentasRolMinimoParaClientesAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VentaRolMinimo> { new(clienteCoincide.IdClientes, idCompania, true, false) });

        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("ciudades", It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Single(resultado.Clientes);
        Assert.Contains("Carlos", resultado.Clientes[0].Nombre);
    }

    /// <summary>
    /// Verifica que filtre por IdSponsor cuando se proporciona.
    /// Con IdSponsor: primero se obtienen ventas completadas del sponsor, se extraen IDs de cliente (contratante/titular)
    /// y solo entre esos clientes se aplica el listado.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConIdSponsor_DeberiaFiltrar()
    {
        var idSponsorBuscado = Guid.NewGuid();
        var idSponsorOtro = Guid.NewGuid();

        var intervinienteConSponsor = CrearInterviniente(
            Guid.NewGuid(), idSponsorBuscado, "CEDULA", "1234567890", "Juan", "Pérez");
        var clienteConSponsor = CrearCliente(Guid.NewGuid(), intervinienteConSponsor.IdIntervinientes, intervinienteConSponsor);

        var request = new ConsultarClientesListadoRequest
        {
            Busqueda = "test",
            Pagina = 1,
            TamanoPagina = 10,
            IdSponsor = idSponsorBuscado
        };

        // Con IdSponsor: ConsultarIdsClientesParaListadoDesdeIntervinientesAsync + ObtenerPorIdsConIntervinienteAsync
        _mockClienteRepositorio
            .Setup(r => r.ConsultarIdsClientesParaListadoDesdeIntervinientesAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                1,
                10,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Guid> { clienteConSponsor.IdClientes }, 1));

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdsConIntervinienteAsync(
                It.Is<IEnumerable<Guid>>(ids => ids.SequenceEqual(new[] { clienteConSponsor.IdClientes })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ClienteEntidad> { clienteConSponsor });

        _mockVentaRepositorio
            .Setup(r => r.ObtenerVentasRolMinimoParaClientesAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VentaRolMinimo>
            {
                new(clienteConSponsor.IdClientes, idSponsorBuscado, false, true)
            });

        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("ciudades", It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);

        _mockServicioCompania
            .Setup(s => s.ObtenerNombreCompaniaAsync(idSponsorBuscado, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<string?>.Exito("Sponsor Test"));

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Single(resultado.Clientes);
        Assert.Equal(idSponsorBuscado.ToString(), resultado.Clientes[0].IdSponsor);
    }

    #endregion

    #region EjecutarAsync - Excepciones

    /// <summary>
    /// Verifica que registre el error y relance la excepción
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRegistrarErrorYRelanzar()
    {
        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };

        _mockServicioCatalogos
            .Setup(s => s.ObtenerValoresEstadoParaFiltroAsync("ESTADO", It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(request));

        _mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>()),
            Times.Once);
    }

    #endregion

    #region DeterminarRol

    /// <summary>
    /// Verifica que los clientes sin ventas (sin rol) no se incluyan en el listado.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinVentas_DeberiaRetornarSinRol()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(
            Guid.NewGuid(), idCompania, "CEDULA", "1234567890", "Pedro", "Gómez");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };

        _mockClienteRepositorio
            .Setup(r => r.ConsultarConIntervinienteAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<ClienteEntidad> { cliente }, 1));

        _mockVentaRepositorio
            .Setup(r => r.ObtenerVentasRolMinimoParaClientesAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VentaRolMinimo>());

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Clientes);
    }

    #endregion

    #region ConstruirNombreCompleto

    /// <summary>
    /// Verifica que use RazonSocial cuando está presente (empresa)
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConRazonSocial_DeberiaUsarRazonSocial()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(
            Guid.NewGuid(), idCompania, "RUC", "1790012345001", null, null,
            razonSocial: "Empresa ABC S.A.");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };

        _mockClienteRepositorio
            .Setup(r => r.ConsultarConIntervinienteAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<ClienteEntidad> { cliente }, 1));

        _mockVentaRepositorio
            .Setup(r => r.ObtenerVentasRolMinimoParaClientesAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VentaRolMinimo> { new(cliente.IdClientes, idCompania, true, false) });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Single(resultado.Clientes);
        Assert.Equal("Empresa ABC S.A.", resultado.Clientes[0].Nombre);
    }

    /// <summary>
    /// Verifica que construya nombre completo de persona con nombres y apellidos
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinRazonSocial_DeberiaUsarNombresYApellidos()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(
            Guid.NewGuid(), idCompania, "CEDULA", "1234567890", "Carlos", "López");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };

        _mockClienteRepositorio
            .Setup(r => r.ConsultarConIntervinienteAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<ClienteEntidad> { cliente }, 1));

        _mockVentaRepositorio
            .Setup(r => r.ObtenerVentasRolMinimoParaClientesAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VentaRolMinimo> { new(cliente.IdClientes, idCompania, true, false) });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Single(resultado.Clientes);
        Assert.Equal("Carlos López", resultado.Clientes[0].Nombre);
    }

    #endregion

    #region ObtenerTipoIdentificador

    /// <summary>
    /// Verifica que retorne CI para tipo identificación CEDULA
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConCedula_DeberiaRetornarCI()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(
            Guid.NewGuid(), idCompania, "CEDULA", "1234567890", "Juan", "Test");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };
        ConfigurarMocksParaClienteUnico(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Single(resultado.Clientes);
        Assert.Equal("CI", resultado.Clientes[0].TipoIdentificador);
    }

    /// <summary>
    /// Verifica que retorne RUC para tipo identificación RUC
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConRuc_DeberiaRetornarRUC()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(
            Guid.NewGuid(), idCompania, "RUC", "1790012345001", null, null,
            razonSocial: "Empresa Test");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };
        ConfigurarMocksParaClienteUnico(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Single(resultado.Clientes);
        Assert.Equal("RUC", resultado.Clientes[0].TipoIdentificador);
    }

    /// <summary>
    /// Verifica que retorne PAS para tipo identificación PASAPORTE
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConPasaporte_DeberiaRetornarPAS()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(
            Guid.NewGuid(), idCompania, "PASAPORTE", "AB123456", "María", "García");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };
        ConfigurarMocksParaClienteUnico(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Single(resultado.Clientes);
        Assert.Equal("PAS", resultado.Clientes[0].TipoIdentificador);
    }

    #endregion

    #region CalcularIniciales

    /// <summary>
    /// Verifica que calcule iniciales de persona correctamente
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConPersona_DeberiaCalcularIniciales()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(
            Guid.NewGuid(), idCompania, "CEDULA", "1234567890", "Juan", "Pérez");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };
        ConfigurarMocksParaClienteUnico(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Single(resultado.Clientes);
        Assert.Equal("JP", resultado.Clientes[0].Iniciales);
    }

    /// <summary>
    /// Verifica que calcule iniciales de empresa correctamente usando primeras letras de cada palabra
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConEmpresa_DeberiaCalcularIniciales()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(
            Guid.NewGuid(), idCompania, "RUC", "1790012345001", null, null,
            razonSocial: "Acme Corp");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };
        ConfigurarMocksParaClienteUnico(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Single(resultado.Clientes);
        Assert.Equal("AC", resultado.Clientes[0].Iniciales);
    }

    #endregion

    #region DeterminarRol - Titular y Contratante

    /// <summary>
    /// Verifica que retorne "Titular" cuando el cliente es titular en alguna venta
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConVentaComoTitular_DeberiaRetornarRolTitular()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(
            Guid.NewGuid(), idCompania, "CEDULA", "1234567890", "Ana", "Torres");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };

        ConfigurarMocksParaClienteUnico(cliente);
        _mockVentaRepositorio
            .Setup(r => r.ObtenerVentasRolMinimoParaClientesAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VentaRolMinimo> { new(cliente.IdClientes, idCompania, true, false) });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Single(resultado.Clientes);
        Assert.Equal("Titular", resultado.Clientes[0].Rol);
    }

    /// <summary>
    /// Verifica que retorne "Contratante" cuando el cliente es solo contratante
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConVentaComoContratante_DeberiaRetornarRolContratante()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(
            Guid.NewGuid(), idCompania, "CEDULA", "1234567890", "Luis", "Moreno");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };

        ConfigurarMocksParaClienteUnico(cliente);
        _mockVentaRepositorio
            .Setup(r => r.ObtenerVentasRolMinimoParaClientesAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VentaRolMinimo> { new(cliente.IdClientes, idCompania, false, true) });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Single(resultado.Clientes);
        Assert.Equal("Contratante", resultado.Clientes[0].Rol);
    }

    /// <summary>
    /// Verifica que el rol Titular tenga prioridad sobre Contratante cuando el cliente tiene ambos roles
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConVentaComoTitularYContratante_DeberiaRetornarRolTitular()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(
            Guid.NewGuid(), idCompania, "CEDULA", "1234567890", "Pedro", "Ruiz");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };

        ConfigurarMocksParaClienteUnico(cliente);
        _mockVentaRepositorio
            .Setup(r => r.ObtenerVentasRolMinimoParaClientesAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VentaRolMinimo>
            {
                new(cliente.IdClientes, idCompania, true, false),
                new(cliente.IdClientes, idCompania, false, true)
            });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Single(resultado.Clientes);
        Assert.Equal("Titular", resultado.Clientes[0].Rol);
    }

    /// <summary>
    /// Verifica que cuando el tipo de identificador es el GUID sin rol, el Rol en el listado sea vacío aunque tenga venta como Titular.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConTipoIdentificadorSinRolYVentaComoTitular_DeberiaRetornarRolVacio()
    {
        const string tipoIdentificadorSinRolGuid = "f7714614-ce86-4e99-8d10-6ee3931d9a36";
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(
            Guid.NewGuid(), idCompania, tipoIdentificadorSinRolGuid, "1234567890", "Usuario", "SinRol");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };

        ConfigurarMocksParaClienteUnico(cliente);
        _mockVentaRepositorio
            .Setup(r => r.ObtenerVentasRolMinimoParaClientesAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VentaRolMinimo> { new(cliente.IdClientes, idCompania, true, false) });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Single(resultado.Clientes);
        Assert.Equal(string.Empty, resultado.Clientes[0].Rol);
    }

    #endregion

    #region ObtenerTipoIdentificador - Casos adicionales

    /// <summary>
    /// Verifica que retorne N/A para tipo identificación vacío o nulo
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConTipoIdentificacionVacio_DeberiaRetornarNA()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(
            Guid.NewGuid(), idCompania, "", "123456", "Rosa", "Vega");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };
        ConfigurarMocksParaClienteUnico(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Single(resultado.Clientes);
        Assert.Equal("N/A", resultado.Clientes[0].TipoIdentificador);
    }

    /// <summary>
    /// Verifica que retorne el tipo original cuando no coincide con ningún tipo conocido
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConTipoIdentificacionDesconocido_DeberiaRetornarTipoOriginal()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(
            Guid.NewGuid(), idCompania, "OTRO_TIPO", "XYZ999", "Marta", "Flores");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };
        ConfigurarMocksParaClienteUnico(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Single(resultado.Clientes);
        Assert.Equal("OTRO_TIPO", resultado.Clientes[0].TipoIdentificador);
    }

    /// <summary>
    /// Verifica que reconozca CI como tipo cédula
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConTipoCI_DeberiaRetornarCI()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(
            Guid.NewGuid(), idCompania, "CI", "1234567890", "Diego", "Soto");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };
        ConfigurarMocksParaClienteUnico(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Single(resultado.Clientes);
        Assert.Equal("CI", resultado.Clientes[0].TipoIdentificador);
    }

    /// <summary>
    /// Verifica que reconozca PAS como tipo pasaporte
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConTipoPAS_DeberiaRetornarPAS()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(
            Guid.NewGuid(), idCompania, "PAS", "AB123456", "Sofía", "Luna");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };
        ConfigurarMocksParaClienteUnico(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Single(resultado.Clientes);
        Assert.Equal("PAS", resultado.Clientes[0].TipoIdentificador);
    }

    #endregion

    #region CalcularIniciales - Casos adicionales

    /// <summary>
    /// Verifica que retorne "??" cuando no hay nombres ni apellidos ni razón social
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinNombresNiApellidos_DeberiaRetornarInterrogacion()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(
            Guid.NewGuid(), idCompania, "CEDULA", "0000000000", null, null);
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };
        ConfigurarMocksParaClienteUnico(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Single(resultado.Clientes);
        Assert.Equal("??", resultado.Clientes[0].Iniciales);
    }

    /// <summary>
    /// Verifica que calcule iniciales con solo nombres (sin apellidos)
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConSoloNombres_DeberiaCalcularInicial()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(
            Guid.NewGuid(), idCompania, "CEDULA", "1111111111", "Fernando", null);
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };
        ConfigurarMocksParaClienteUnico(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Single(resultado.Clientes);
        Assert.Equal("F", resultado.Clientes[0].Iniciales);
    }

    /// <summary>
    /// Verifica que calcule iniciales de empresa con una sola palabra
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConEmpresaUnaPalabra_DeberiaCalcularIniciales()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(
            Guid.NewGuid(), idCompania, "RUC", "1790012345001", null, null,
            razonSocial: "Microsoft");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };
        ConfigurarMocksParaClienteUnico(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Single(resultado.Clientes);
        Assert.Equal("M", resultado.Clientes[0].Iniciales);
    }

    #endregion

    #region ConstruirNombreCompleto - Casos adicionales

    /// <summary>
    /// Verifica que retorne "Sin nombre" cuando no hay nombres, apellidos ni razón social
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinNombresNiRazonSocial_DeberiaRetornarSinNombre()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(
            Guid.NewGuid(), idCompania, "CEDULA", "0000000001", null, null);
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };
        ConfigurarMocksParaClienteUnico(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Single(resultado.Clientes);
        Assert.Equal("Sin nombre", resultado.Clientes[0].Nombre);
    }

    /// <summary>
    /// Verifica que construya nombre solo con apellidos cuando no hay nombres
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConSoloApellidos_DeberiaUsarApellidos()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(
            Guid.NewGuid(), idCompania, "CEDULA", "2222222222", null, "Gómez");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };
        ConfigurarMocksParaClienteUnico(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Single(resultado.Clientes);
        Assert.Equal("Gómez", resultado.Clientes[0].Nombre);
    }

    #endregion

    #region EjecutarAsync - Agrupación de ventas titular != contratante

    /// <summary>
    /// Verifica que las ventas se agrupen correctamente cuando titular y contratante son distintos
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConVentaTitularDiferenteContratante_DeberiaAgruparAmbos()
    {
        var idCompania = Guid.NewGuid();
        var intervinienteTitular = CrearInterviniente(Guid.NewGuid(), idCompania, "CEDULA", "1111111111", "Titular", "Uno");
        var clienteTitular = CrearCliente(Guid.NewGuid(), intervinienteTitular.IdIntervinientes, intervinienteTitular);
        var intervinienteContratante = CrearInterviniente(Guid.NewGuid(), idCompania, "CEDULA", "2222222222", "Contratante", "Dos");
        var clienteContratante = CrearCliente(Guid.NewGuid(), intervinienteContratante.IdIntervinientes, intervinienteContratante);

        var request = new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 };

        _mockClienteRepositorio
            .Setup(r => r.ConsultarIdsClientesParaListadoDesdeIntervinientesAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Guid> { clienteTitular.IdClientes, clienteContratante.IdClientes }, 2));
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdsConIntervinienteAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ClienteEntidad> { clienteTitular, clienteContratante });
        _mockVentaRepositorio
            .Setup(r => r.ObtenerVentasRolMinimoParaClientesAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VentaRolMinimo>
            {
                new(clienteTitular.IdClientes, idCompania, true, false),
                new(clienteContratante.IdClientes, idCompania, false, true)
            });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Equal(2, resultado.Clientes.Count);
        Assert.Equal("Titular", resultado.Clientes.First(c => c.Nombre == "Titular Uno").Rol);
        Assert.Equal("Contratante", resultado.Clientes.First(c => c.Nombre == "Contratante Dos").Rol);
    }

    /// <summary>
    /// Verifica que ventas con IdClienteTipoContratante vacío no se agrupen por contratante
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConVentaContratanteVacio_NoDeberiaAgruparContratante()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(Guid.NewGuid(), idCompania, "CEDULA", "8080808080", "Solo", "Titular");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        ConfigurarMocksConVentas(cliente, new List<VentaRolMinimo> { new(cliente.IdClientes, idCompania, true, false) });

        var resultado = await _casoDeUso.EjecutarAsync(new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 });

        Assert.Single(resultado.Clientes);
        Assert.Equal("Titular", resultado.Clientes[0].Rol);
    }

    #endregion

    #region ObtenerNombreCiudadAsync - Ramas adicionales del catálogo

    /// <summary>
    /// Verifica que retorne ubicación vacía cuando el catálogo tiene variables vacías
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConCatalogoVariablesVacias_DeberiaRetornarUbicacionVacia()
    {
        var interviniente = CrearInterviniente(Guid.NewGuid(), Guid.NewGuid(), "CEDULA", "8888888888", "Clara", "Rojas",
            idCatCiudad: Guid.NewGuid().ToString());
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        ConfigurarMocksParaClienteConCatalogo(cliente,
            new CatalogoCompleto { Codigo = "ciudades", Variables = new List<CatalogoVariable>() });

        var resultado = await _casoDeUso.EjecutarAsync(new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 });

        Assert.Equal(string.Empty, resultado.Clientes[0].Ubicacion);
    }

    /// <summary>
    /// Verifica que retorne ubicación vacía cuando el catálogo es null
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConCatalogoNull_DeberiaRetornarUbicacionVacia()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(Guid.NewGuid(), idCompania, "CEDULA", "7777777770", "Nulo", "Cat",
            idCatCiudad: Guid.NewGuid().ToString());
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        ConfigurarMocksParaClienteUnico(cliente);
        _mockVentaRepositorio
            .Setup(r => r.ObtenerVentasRolMinimoParaClientesAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VentaRolMinimo> { new(cliente.IdClientes, idCompania, true, false) });
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("ciudades", It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);

        var resultado = await _casoDeUso.EjecutarAsync(new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 });

        Assert.Single(resultado.Clientes);
        Assert.Equal(string.Empty, resultado.Clientes[0].Ubicacion);
    }

    /// <summary>
    /// Verifica que no retorne ciudades inactivas del catálogo
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConCiudadInactivaEnCatalogo_DeberiaRetornarUbicacionVacia()
    {
        var idCiudad = Guid.NewGuid();
        var interviniente = CrearInterviniente(Guid.NewGuid(), Guid.NewGuid(), "CEDULA", "9090909090", "Inact", "Ciudad",
            idCatCiudad: idCiudad.ToString());
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        ConfigurarMocksParaClienteConCatalogo(cliente, new CatalogoCompleto
        {
            Codigo = "ciudades",
            Variables = new List<CatalogoVariable>
            { new() { CodigoVariable = "INACTIVA", IdCatalogoDetalles = idCiudad, Descripcion = "Ciudad Inactiva", EstaActiva = false } }
        });

        var resultado = await _casoDeUso.EjecutarAsync(new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 });

        Assert.Equal(string.Empty, resultado.Clientes[0].Ubicacion);
    }

    /// <summary>
    /// Verifica que la búsqueda funcione filtrando por ubicación
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConBusquedaPorUbicacion_DeberiaFiltrar()
    {
        var idCiudad = Guid.NewGuid();
        var interviniente = CrearInterviniente(Guid.NewGuid(), Guid.NewGuid(), "CEDULA", "3030303030", "Ubicado", "Test",
            idCatCiudad: idCiudad.ToString());
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        ConfigurarMocksParaClienteConCatalogo(cliente, new CatalogoCompleto
        {
            Codigo = "ciudades",
            Variables = new List<CatalogoVariable>
            { new() { CodigoVariable = "AMBATO", IdCatalogoDetalles = idCiudad, Descripcion = "Ambato", EstaActiva = true } }
        });

        var resultado = await _casoDeUso.EjecutarAsync(
            new ConsultarClientesListadoRequest { Pagina = 1, TamanoPagina = 10, Busqueda = "Ambato" });

        Assert.Single(resultado.Clientes);
        Assert.Equal("Ambato", resultado.Clientes[0].Ubicacion);
    }

    #endregion

    #region EjecutarAsync - Cliente inactivo

    /// <summary>
    /// Verifica que los clientes inactivos sean filtrados
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConClienteInactivo_DeberiaFiltrar()
    {
        var interviniente = CrearInterviniente(Guid.NewGuid(), Guid.NewGuid(), "CEDULA", "4040404040", "Inactivo", "Cliente");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);

        typeof(ClienteEntidad).BaseType!
            .GetProperty("Activo")!
            .GetSetMethod(nonPublic: true)!
            .Invoke(cliente, new object[] { false });

        ConfigurarMocksParaClienteUnico(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 });

        Assert.Empty(resultado.Clientes);
    }

    #endregion

    #region EjecutarAsync - Campos del DTO de respuesta

    /// <summary>
    /// Verifica que el Id del DTO sea el string del GUID del cliente
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConCliente_DeberiaRetornarIdComoString()
    {
        var interviniente = CrearInterviniente(Guid.NewGuid(), Guid.NewGuid(), "CEDULA", "1414141414", "IdTest", "Verif");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);
        ConfigurarMocksParaClienteUnico(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 });

        Assert.Equal(cliente.IdClientes.ToString(), resultado.Clientes[0].Id);
    }

    /// <summary>
    /// Verifica que retorne identificador vacío cuando NumeroIdentificacion es null
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConNumeroIdentificacionNull_DeberiaRetornarVacio()
    {
        var interviniente = CrearInterviniente(Guid.NewGuid(), Guid.NewGuid(), "CEDULA", null, "Sin", "Identificacion");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);
        ConfigurarMocksParaClienteUnico(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 });

        Assert.Equal(string.Empty, resultado.Clientes[0].Identificador);
    }

    /// <summary>
    /// Verifica que IdUbicacion contenga el valor cuando la ciudad está configurada
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConIdCatCiudad_DeberiaRetornarIdUbicacion()
    {
        var interviniente = CrearInterviniente(Guid.NewGuid(), Guid.NewGuid(), "CEDULA", "5050505050", "Lojano", "Test", idCatCiudad: "LOJA");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);
        ConfigurarMocksParaClienteUnico(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 });

        Assert.Equal("LOJA", resultado.Clientes[0].IdUbicacion);
    }

    /// <summary>
    /// Verifica que IdUbicacion sea vacío cuando no hay ciudad
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinIdCatCiudad_DeberiaRetornarIdUbicacionVacio()
    {
        var interviniente = CrearInterviniente(Guid.NewGuid(), Guid.NewGuid(), "CEDULA", "6060606060", "SinCiudad", "Test");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);
        ConfigurarMocksParaClienteUnico(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 });

        Assert.Equal(string.Empty, resultado.Clientes[0].IdUbicacion);
    }

    /// <summary>
    /// Verifica que el NombreSponsor use el formato genérico con los primeros 8 caracteres del GUID
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinVentasConSponsor_DeberiaUsarNombreSponsorGenerico()
    {
        var idCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(Guid.NewGuid(), idCompania, "CEDULA", "7070707070", "Genérico", "Sponsor");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);
        ConfigurarMocksParaClienteUnico(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 });

        Assert.Equal($"Sponsor {idCompania.ToString()[..8]}", resultado.Clientes[0].NombreSponsor);
    }

    /// <summary>
    /// Verifica que calcule iniciales de empresa con más de 5 palabras (toma máximo 5)
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConEmpresaMuchasPalabras_DeberiaLimitarInicialesA5()
    {
        var interviniente = CrearInterviniente(Guid.NewGuid(), Guid.NewGuid(), "RUC", "1790099999001", null, null,
            razonSocial: "Alfa Beta Gamma Delta Epsilon Zeta");
        var cliente = CrearCliente(Guid.NewGuid(), interviniente.IdIntervinientes, interviniente);
        ConfigurarMocksParaClienteUnico(cliente);

        var resultado = await _casoDeUso.EjecutarAsync(new ConsultarClientesListadoRequest { Busqueda = "test", Pagina = 1, TamanoPagina = 10 });

        Assert.Equal("ABGDE", resultado.Clientes[0].Iniciales);
    }

    /// <summary>
    /// Verifica que sin paginación retorne clientes activos correctamente
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinPaginacionConClientesActivos_DeberiaRetornarTodos()
    {
        var idCompania = Guid.NewGuid();
        var interviniente1 = CrearInterviniente(Guid.NewGuid(), idCompania, "CEDULA", "1212121212", "Uno", "Primero");
        var cliente1 = CrearCliente(Guid.NewGuid(), interviniente1.IdIntervinientes, interviniente1);
        var interviniente2 = CrearInterviniente(Guid.NewGuid(), idCompania, "CEDULA", "3434343434", "Dos", "Segundo");
        var cliente2 = CrearCliente(Guid.NewGuid(), interviniente2.IdIntervinientes, interviniente2);

        _mockClienteRepositorio
            .Setup(r => r.ConsultarIdsClientesParaListadoDesdeIntervinientesAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Guid> { cliente1.IdClientes, cliente2.IdClientes }, 2));
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdsConIntervinienteAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ClienteEntidad> { cliente1, cliente2 });
        _mockVentaRepositorio
            .Setup(r => r.ObtenerVentasRolMinimoParaClientesAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VentaRolMinimo>
            {
                new(cliente1.IdClientes, idCompania, true, false),
                new(cliente2.IdClientes, idCompania, true, false)
            });

        var resultado = await _casoDeUso.EjecutarAsync(new ConsultarClientesListadoRequest { Busqueda = "test" });

        Assert.Equal(2, resultado.Clientes.Count);
        Assert.Null(resultado.Pagina);
        Assert.Null(resultado.TamanoPagina);
    }

    #endregion

    #region Helpers privados

    /// <summary>
    /// Crea una venta donde el cliente es titular, para que tenga rol y se incluya en el listado.
    /// </summary>
    private static Venta CrearVentaConClienteTitular(Guid idCliente)
    {
        return new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdCompania = Guid.NewGuid(),
            IdClienteTipoTitular = idCliente,
            IdClienteTipoContratante = Guid.Empty,
            IdIntervinienteTipoFacturacion = Guid.Empty
        };
    }

    /// <summary>
    /// Configura los mocks para un único cliente con ventas (rol mínimo) asociadas
    /// </summary>
    private void ConfigurarMocksConVentas(ClienteEntidad cliente, List<VentaRolMinimo> ventasRol)
    {
        _mockClienteRepositorio
            .Setup(r => r.ConsultarIdsClientesParaListadoDesdeIntervinientesAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Guid> { cliente.IdClientes }, 1));
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdsConIntervinienteAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ClienteEntidad> { cliente });
        _mockVentaRepositorio
            .Setup(r => r.ObtenerVentasRolMinimoParaClientesAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventasRol);
    }

    /// <summary>
    /// Configura los mocks para un único cliente con catálogo de ciudades.
    /// Incluye rol mínimo (titular) para que el cliente se muestre en el listado.
    /// </summary>
    private void ConfigurarMocksParaClienteConCatalogo(ClienteEntidad cliente, CatalogoCompleto catalogo)
    {
        var idCompania = cliente.Interviniente?.IdCompania ?? Guid.NewGuid();
        _mockClienteRepositorio
            .Setup(r => r.ConsultarIdsClientesParaListadoDesdeIntervinientesAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Guid> { cliente.IdClientes }, 1));
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdsConIntervinienteAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ClienteEntidad> { cliente });
        _mockVentaRepositorio
            .Setup(r => r.ObtenerVentasRolMinimoParaClientesAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VentaRolMinimo> { new(cliente.IdClientes, idCompania, true, false) });
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("ciudades", It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogo);
    }

    /// <summary>
    /// Configura los mocks para un único cliente en el repositorio paginado.
    /// Incluye rol mínimo (titular) para que el cliente se muestre en el listado.
    /// </summary>
    private void ConfigurarMocksParaClienteUnico(ClienteEntidad cliente)
    {
        var idCompania = cliente.Interviniente?.IdCompania ?? Guid.NewGuid();
        _mockClienteRepositorio
            .Setup(r => r.ConsultarIdsClientesParaListadoDesdeIntervinientesAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Guid> { cliente.IdClientes }, 1));
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdsConIntervinienteAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ClienteEntidad> { cliente });

        _mockVentaRepositorio
            .Setup(r => r.ObtenerVentasRolMinimoParaClientesAsync(
                It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VentaRolMinimo> { new(cliente.IdClientes, idCompania, true, false) });
    }

    /// <summary>
    /// Crea un cliente con su IdClientes y opcionalmente un interviniente asociado
    /// </summary>
    private static ClienteEntidad CrearCliente(
        Guid idClientes,
        Guid idIntervinientes,
        Interviniente? interviniente = null)
    {
        var configuracion = new ClienteEntidad.ClienteConfiguracion();
        var cliente = new ClienteEntidad(idIntervinientes, configuracion, "test-user");

        EstablecerPropiedad(cliente, "IdClientes", idClientes);

        if (interviniente != null)
        {
            EstablecerCampoNavegacion(cliente, "Interviniente", interviniente);
        }

        return cliente;
    }

    /// <summary>
    /// Crea un interviniente con los datos especificados
    /// </summary>
    private static Interviniente CrearInterviniente(
        Guid idIntervinientes,
        Guid idCompania,
        string tipoIdentificacion,
        string? numeroIdentificacion,
        string? nombres,
        string? apellidos,
        string? razonSocial = null,
        string? idCatCiudad = null)
    {
        var datos = new DatosInterviniente(
            IdCompania: idCompania,
            IdCatTipoIdentificacion: tipoIdentificacion,
            NumeroIdentificacion: numeroIdentificacion,
            Nombres: nombres,
            Apellidos: apellidos,
            IdCatProvincia: null,
            IdCatCiudad: idCatCiudad,
            Direccion: "Calle Test 123",
            RazonSocial: razonSocial);

        var interviniente = new Interviniente(datos, "test-user");
        EstablecerPropiedad(interviniente, "IdIntervinientes", idIntervinientes);
        return interviniente;
    }

    /// <summary>
    /// Establece una propiedad usando reflection (para propiedades con setter privado)
    /// </summary>
    private static void EstablecerPropiedad(object objeto, string nombrePropiedad, object valor)
    {
        var propiedad = objeto.GetType().GetProperty(
            nombrePropiedad,
            BindingFlags.Public | BindingFlags.Instance);
        var setter = propiedad?.GetSetMethod(nonPublic: true);
        setter?.Invoke(objeto, new[] { valor });
    }

    /// <summary>
    /// Establece un campo de navegación (backing field) usando reflection
    /// </summary>
    private static void EstablecerCampoNavegacion(object objeto, string nombrePropiedad, object valor)
    {
        var tipo = objeto.GetType();
        var campo = tipo.GetField(
            $"<{nombrePropiedad}>k__BackingField",
            BindingFlags.NonPublic | BindingFlags.Instance);
        campo?.SetValue(objeto, valor);
    }

    #endregion
}
