using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Perfil.Core.Aplicacion.CasosDeUso;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Constantes;
using SaludSa.Perfil.Core.Dominio.ValueObjects;
using SaludSa.Perfil.Core.Puertos;

namespace SaludSa.Perfil.Core.PruebasUnitarias.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ListarPerfilesCasoDeUso"/>
/// </summary>
public class ListarPerfilesCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IRepositorioPerfil> _mockRepositorio;
    private readonly Mock<IServicioMenuExterno> _mockServicioMenu;
    private readonly Mock<ILoggerPort> _mockLoggerEventGrid;
    private readonly ListarPerfilesCasoDeUso _casoDeUso;

    public ListarPerfilesCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IRepositorioPerfil>();
        _mockServicioMenu = new Mock<IServicioMenuExterno>();
        _mockLoggerEventGrid = new Mock<ILoggerPort>();
        _casoDeUso = new ListarPerfilesCasoDeUso(
            _mockRepositorio.Object,
            _mockServicioMenu.Object,
            _mockLoggerEventGrid.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ListarPerfilesCasoDeUso(
                null!,
                _mockServicioMenu.Object,
                _mockLoggerEventGrid.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioMenuNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ListarPerfilesCasoDeUso(
                _mockRepositorio.Object,
                null!,
                _mockLoggerEventGrid.Object));

        Assert.Equal("servicioMenu", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerEventGridNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ListarPerfilesCasoDeUso(
                _mockRepositorio.Object,
                _mockServicioMenu.Object,
                null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_SinFiltros_DeberiaRetornarTodosLosPerfiles()
    {
        // Arrange
        var perfilesEsperados = new List<PerfilItemDto>
        {
            new PerfilItemDto(
                IdPerfil: Guid.NewGuid(),
                CodigoPerfil: "PERFIL1",
                NombrePerfil: "Perfil 1",
                DescripcionPerfil: "Descripción 1",
                Activo: true,
                IdCompania: Guid.NewGuid(),
                IdAffinity: 1),
            new PerfilItemDto(
                IdPerfil: Guid.NewGuid(),
                CodigoPerfil: "PERFIL2",
                NombrePerfil: "Perfil 2",
                DescripcionPerfil: "Descripción 2",
                Activo: true,
                IdCompania: Guid.NewGuid(),
                IdAffinity: 2)
        };

        _mockRepositorio
            .Setup(r => r.ConsultarTodosLosPerfilesAsync(
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(perfilesEsperados);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync();

        // Assert
        Assert.NotNull(resultado);
        Assert.False(resultado.TienePaginacion);
        Assert.NotNull(resultado.Datos);
        Assert.Equal(2, resultado.Datos.Count);
        Assert.Equal(perfilesEsperados[0].IdPerfil, resultado.Datos[0].IdPerfil);
        Assert.Equal(perfilesEsperados[1].IdPerfil, resultado.Datos[1].IdPerfil);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_SinFiltros_DeberiaRetornarPerfilesPaginados()
    {
        // Arrange
        var pagina = 1;
        var tamanoPagina = 10;
        var totalRegistros = 25;
        var perfilesEsperados = new List<PerfilItemDto>
        {
            new PerfilItemDto(
                IdPerfil: Guid.NewGuid(),
                CodigoPerfil: "PERFIL1",
                NombrePerfil: "Perfil 1",
                DescripcionPerfil: "Descripción 1",
                Activo: true,
                IdCompania: Guid.NewGuid(),
                IdAffinity: 1)
        };

        _mockRepositorio
            .Setup(r => r.ConsultarPerfilesAsync(
                null,
                null,
                pagina,
                tamanoPagina,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((perfilesEsperados, totalRegistros));

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(
            pagina: pagina,
            tamanoPagina: tamanoPagina);

        // Assert
        Assert.NotNull(resultado);
        Assert.True(resultado.TienePaginacion);
        Assert.Equal(pagina, resultado.Pagina);
        Assert.Equal(tamanoPagina, resultado.TamanoPagina);
        Assert.Equal(totalRegistros, resultado.TotalRegistros);
        Assert.NotNull(resultado.Datos);
        Assert.Single(resultado.Datos);
    }

    [Fact]
    public async Task EjecutarAsync_ConFiltroIdCompania_DeberiaFiltrarPorCompania()
    {
        // Arrange
        var idCompania = Guid.NewGuid();
        var perfilesEsperados = new List<PerfilItemDto>
        {
            new PerfilItemDto(
                IdPerfil: Guid.NewGuid(),
                CodigoPerfil: "PERFIL1",
                NombrePerfil: "Perfil 1",
                DescripcionPerfil: "Descripción 1",
                Activo: true,
                IdCompania: idCompania,
                IdAffinity: 1)
        };

        _mockRepositorio
            .Setup(r => r.ConsultarTodosLosPerfilesAsync(
                idCompania,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(perfilesEsperados);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(idCompania: idCompania);

        // Assert
        Assert.NotNull(resultado);
        Assert.False(resultado.TienePaginacion);
        Assert.NotNull(resultado.Datos);
        Assert.Single(resultado.Datos);
        Assert.Equal(idCompania, resultado.Datos[0].IdCompania);
        _mockRepositorio.Verify(
            r => r.ConsultarTodosLosPerfilesAsync(
                idCompania,
                null,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConFiltroVentasTrue_ComponenteEncontrado_DeberiaFiltrarPorComponente()
    {
        // Arrange
        var idComponenteVentas = Guid.NewGuid();
        var componenteVentas = new ComponenteMenuVO(
            Id: idComponenteVentas,
            Codigo: CodigosComponenteUI.VENTAS,
            Nombre: "Ventas",
            Icono: "shopping_cart",
            Ruta: "/ventas",
            Orden: 1,
            EsVisible: true,
            Activo: true,
            IdComponentePadre: null);

        var perfilesEsperados = new List<PerfilItemDto>
        {
            new PerfilItemDto(
                IdPerfil: Guid.NewGuid(),
                CodigoPerfil: "PERFIL_VENTAS",
                NombrePerfil: "Perfil Ventas",
                DescripcionPerfil: "Perfil con acceso a ventas",
                Activo: true,
                IdCompania: Guid.NewGuid(),
                IdAffinity: 1)
        };

        _mockServicioMenu
            .Setup(s => s.ObtenerComponentePorCodigoAsync(
                CodigosComponenteUI.VENTAS,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(componenteVentas);

        _mockRepositorio
            .Setup(r => r.ConsultarTodosLosPerfilesAsync(
                null,
                idComponenteVentas,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(perfilesEsperados);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(ventas: true);

        // Assert
        Assert.NotNull(resultado);
        Assert.False(resultado.TienePaginacion);
        Assert.NotNull(resultado.Datos);
        Assert.Single(resultado.Datos);
        _mockServicioMenu.Verify(
            s => s.ObtenerComponentePorCodigoAsync(
                CodigosComponenteUI.VENTAS,
                It.IsAny<CancellationToken>()),
            Times.Once);
        _mockRepositorio.Verify(
            r => r.ConsultarTodosLosPerfilesAsync(
                null,
                idComponenteVentas,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConFiltroVentasTrue_ComponenteNoEncontrado_DeberiaRetornarTodosLosPerfiles()
    {
        // Arrange
        var perfilesEsperados = new List<PerfilItemDto>
        {
            new PerfilItemDto(
                IdPerfil: Guid.NewGuid(),
                CodigoPerfil: "PERFIL1",
                NombrePerfil: "Perfil 1",
                DescripcionPerfil: "Descripción 1",
                Activo: true,
                IdCompania: Guid.NewGuid(),
                IdAffinity: 1)
        };

        _mockServicioMenu
            .Setup(s => s.ObtenerComponentePorCodigoAsync(
                CodigosComponenteUI.VENTAS,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ComponenteMenuVO?)null);

        _mockRepositorio
            .Setup(r => r.ConsultarTodosLosPerfilesAsync(
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(perfilesEsperados);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(ventas: true);

        // Assert
        Assert.NotNull(resultado);
        Assert.False(resultado.TienePaginacion);
        Assert.NotNull(resultado.Datos);
        Assert.Single(resultado.Datos);
        _mockServicioMenu.Verify(
            s => s.ObtenerComponentePorCodigoAsync(
                CodigosComponenteUI.VENTAS,
                It.IsAny<CancellationToken>()),
            Times.Once);
        _mockRepositorio.Verify(
            r => r.ConsultarTodosLosPerfilesAsync(
                null,
                null,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConFiltroVentasFalse_NoDeberiaFiltrarPorComponente()
    {
        // Arrange
        var perfilesEsperados = new List<PerfilItemDto>
        {
            new PerfilItemDto(
                IdPerfil: Guid.NewGuid(),
                CodigoPerfil: "PERFIL1",
                NombrePerfil: "Perfil 1",
                DescripcionPerfil: "Descripción 1",
                Activo: true,
                IdCompania: Guid.NewGuid(),
                IdAffinity: 1)
        };

        _mockRepositorio
            .Setup(r => r.ConsultarTodosLosPerfilesAsync(
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(perfilesEsperados);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(ventas: false);

        // Assert
        Assert.NotNull(resultado);
        Assert.False(resultado.TienePaginacion);
        Assert.NotNull(resultado.Datos);
        Assert.Single(resultado.Datos);
        _mockServicioMenu.Verify(
            s => s.ObtenerComponentePorCodigoAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
        _mockRepositorio.Verify(
            r => r.ConsultarTodosLosPerfilesAsync(
                null,
                null,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConFiltroVentasNull_NoDeberiaFiltrarPorComponente()
    {
        // Arrange
        var perfilesEsperados = new List<PerfilItemDto>
        {
            new PerfilItemDto(
                IdPerfil: Guid.NewGuid(),
                CodigoPerfil: "PERFIL1",
                NombrePerfil: "Perfil 1",
                DescripcionPerfil: "Descripción 1",
                Activo: true,
                IdCompania: Guid.NewGuid(),
                IdAffinity: 1)
        };

        _mockRepositorio
            .Setup(r => r.ConsultarTodosLosPerfilesAsync(
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(perfilesEsperados);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(ventas: null);

        // Assert
        Assert.NotNull(resultado);
        Assert.False(resultado.TienePaginacion);
        Assert.NotNull(resultado.Datos);
        Assert.Single(resultado.Datos);
        _mockServicioMenu.Verify(
            s => s.ObtenerComponentePorCodigoAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
        _mockRepositorio.Verify(
            r => r.ConsultarTodosLosPerfilesAsync(
                null,
                null,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConFiltrosCombinados_DeberiaAplicarTodosLosFiltros()
    {
        // Arrange
        var idCompania = Guid.NewGuid();
        var idComponenteVentas = Guid.NewGuid();
        var pagina = 1;
        var tamanoPagina = 10;
        var totalRegistros = 5;

        var componenteVentas = new ComponenteMenuVO(
            Id: idComponenteVentas,
            Codigo: CodigosComponenteUI.VENTAS,
            Nombre: "Ventas",
            Icono: "shopping_cart",
            Ruta: "/ventas",
            Orden: 1,
            EsVisible: true,
            Activo: true,
            IdComponentePadre: null);

        var perfilesEsperados = new List<PerfilItemDto>
        {
            new PerfilItemDto(
                IdPerfil: Guid.NewGuid(),
                CodigoPerfil: "PERFIL_VENTAS",
                NombrePerfil: "Perfil Ventas",
                DescripcionPerfil: "Perfil con acceso a ventas",
                Activo: true,
                IdCompania: idCompania,
                IdAffinity: 1)
        };

        _mockServicioMenu
            .Setup(s => s.ObtenerComponentePorCodigoAsync(
                CodigosComponenteUI.VENTAS,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(componenteVentas);

        _mockRepositorio
            .Setup(r => r.ConsultarPerfilesAsync(
                idCompania,
                idComponenteVentas,
                pagina,
                tamanoPagina,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((perfilesEsperados, totalRegistros));

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(
            idCompania: idCompania,
            ventas: true,
            pagina: pagina,
            tamanoPagina: tamanoPagina);

        // Assert
        Assert.NotNull(resultado);
        Assert.True(resultado.TienePaginacion);
        Assert.Equal(pagina, resultado.Pagina);
        Assert.Equal(tamanoPagina, resultado.TamanoPagina);
        Assert.Equal(totalRegistros, resultado.TotalRegistros);
        Assert.NotNull(resultado.Datos);
        Assert.Single(resultado.Datos);
        _mockServicioMenu.Verify(
            s => s.ObtenerComponentePorCodigoAsync(
                CodigosComponenteUI.VENTAS,
                It.IsAny<CancellationToken>()),
            Times.Once);
        _mockRepositorio.Verify(
            r => r.ConsultarPerfilesAsync(
                idCompania,
                idComponenteVentas,
                pagina,
                tamanoPagina,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConInvalidOperationException_DeberiaLanzarErrorOperacionExceptionYLoguear()
    {
        // Arrange
        var excepcionOriginal = new InvalidOperationException("Error en repositorio");

        _mockRepositorio
            .Setup(r => r.ConsultarTodosLosPerfilesAsync(
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcionOriginal);

        // Act & Assert
        var excepcion = await Assert.ThrowsAsync<ErrorOperacionException>(
            () => _casoDeUso.EjecutarAsync());

        Assert.Equal("Error al consultar los perfiles del sistema", excepcion.Message);
        Assert.NotNull(excepcion.InnerException);
        Assert.Equal(excepcionOriginal, excepcion.InnerException);
        _mockLoggerEventGrid.Verify(
            l => l.Error(
                "Error al consultar perfiles",
                excepcionOriginal),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionGenerica_DeberiaLanzarErrorOperacionExceptionYLoguear()
    {
        // Arrange
        var excepcionOriginal = new Exception("Error genérico");

        _mockRepositorio
            .Setup(r => r.ConsultarTodosLosPerfilesAsync(
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcionOriginal);

        // Act & Assert
        var excepcion = await Assert.ThrowsAsync<ErrorOperacionException>(
            () => _casoDeUso.EjecutarAsync());

        Assert.Equal("Error inesperado al consultar los perfiles del sistema", excepcion.Message);
        Assert.NotNull(excepcion.InnerException);
        Assert.Equal(excepcionOriginal, excepcion.InnerException);
        _mockLoggerEventGrid.Verify(
            l => l.Error(
                "Error al consultar perfiles",
                excepcionOriginal),
            Times.Once);
    }
}
