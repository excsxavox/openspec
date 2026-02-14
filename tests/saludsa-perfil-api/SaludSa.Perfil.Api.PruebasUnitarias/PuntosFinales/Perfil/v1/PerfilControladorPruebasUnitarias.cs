using Moq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Perfil.Api.PuntosFinales.Perfil.v1;
using SaludSa.Perfil.Core.Aplicacion.CasosDeUso;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Puertos;

namespace SaludSa.Perfil.Api.PruebasUnitarias.PuntosFinales.Perfil.v1;

/// <summary>
/// Pruebas unitarias para el endpoint ListarPerfiles del controlador PerfilControlador
/// </summary>
public class PerfilControladorPruebasUnitarias
{
    private readonly Mock<CasosDeUsoPerfilOpciones> _mockCasosDeUso;
    private readonly Mock<ListarPerfilesCasoDeUso> _mockListarPerfilesCasoDeUso;
    private readonly Mock<ILoggerPort> _mockLoggerEventGrid;
    private readonly PerfilControlador _controlador;

    public PerfilControladorPruebasUnitarias()
    {
        _mockListarPerfilesCasoDeUso = new Mock<ListarPerfilesCasoDeUso>(
            Mock.Of<IRepositorioPerfil>(),
            Mock.Of<IServicioMenuExterno>(),
            Mock.Of<ILoggerPort>());
        
        _mockCasosDeUso = new Mock<CasosDeUsoPerfilOpciones>();
        _mockCasosDeUso.Object.ListarPerfiles = _mockListarPerfilesCasoDeUso.Object;
        
        _mockLoggerEventGrid = new Mock<ILoggerPort>();
        
        _controlador = new PerfilControlador(
            _mockCasosDeUso.Object,
            _mockLoggerEventGrid.Object);
        
        // Configurar contexto HTTP básico
        _controlador.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
    }

    [Fact]
    public async Task ListarPerfiles_SinPaginacion_SinFiltros_DeberiaRetornarOk()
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

        var respuestaRepositorio = RespuestaConsultaRepositorio<PerfilItemDto>.SinPaginacion(perfilesEsperados);

        _mockListarPerfilesCasoDeUso
            .Setup(c => c.EjecutarAsync(
                null,
                null,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaRepositorio);

        // Act
        var resultado = await _controlador.ListarPerfiles();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<List<PerfilItemDto>>>(okResult.Value);
        Assert.NotNull(respuesta);
        Assert.True(respuesta.Success);
        Assert.Equal(200, respuesta.StatusCode);
        Assert.NotNull(respuesta.Data);
        Assert.Equal(2, respuesta.Data.Count);
        Assert.Equal(perfilesEsperados[0].IdPerfil, respuesta.Data[0].IdPerfil);
        Assert.Equal(perfilesEsperados[1].IdPerfil, respuesta.Data[1].IdPerfil);
    }

    [Fact]
    public async Task ListarPerfiles_ConPaginacion_DeberiaRetornarOkConDatosPaginados()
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

        var respuestaRepositorio = RespuestaConsultaRepositorio<PerfilItemDto>.ConPaginacion(
            datos: perfilesEsperados,
            totalRegistros: totalRegistros,
            pagina: pagina,
            tamanoPagina: tamanoPagina);

        _mockListarPerfilesCasoDeUso
            .Setup(c => c.EjecutarAsync(
                null,
                null,
                pagina,
                tamanoPagina,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaRepositorio);

        // Act
        var resultado = await _controlador.ListarPerfiles(
            pagina: pagina,
            tamanoPagina: tamanoPagina);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<DatosPaginados<PerfilItemDto>>>(okResult.Value);
        Assert.NotNull(respuesta);
        Assert.True(respuesta.Success);
        Assert.Equal(200, respuesta.StatusCode);
        Assert.NotNull(respuesta.Data);
        Assert.Equal(pagina, respuesta.Data.Pagina);
        Assert.Equal(tamanoPagina, respuesta.Data.TamanoPagina);
        Assert.Equal(totalRegistros, respuesta.Data.TotalRegistros);
        Assert.NotNull(respuesta.Data.Datos);
        Assert.Single(respuesta.Data.Datos);
    }

    [Fact]
    public async Task ListarPerfiles_ConFiltroIdCompania_DeberiaFiltrarPorCompania()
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

        var respuestaRepositorio = RespuestaConsultaRepositorio<PerfilItemDto>.SinPaginacion(perfilesEsperados);

        _mockListarPerfilesCasoDeUso
            .Setup(c => c.EjecutarAsync(
                idCompania,
                null,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaRepositorio);

        // Act
        var resultado = await _controlador.ListarPerfiles(idCompania: idCompania);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<List<PerfilItemDto>>>(okResult.Value);
        Assert.NotNull(respuesta);
        Assert.True(respuesta.Success);
        Assert.Equal(200, respuesta.StatusCode);
        Assert.NotNull(respuesta.Data);
        Assert.Single(respuesta.Data);
        Assert.Equal(idCompania, respuesta.Data[0].IdCompania);
        _mockListarPerfilesCasoDeUso.Verify(
            c => c.EjecutarAsync(
                idCompania,
                null,
                null,
                null,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ListarPerfiles_ConFiltroVentasTrue_DeberiaFiltrarPorVentas()
    {
        // Arrange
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

        var respuestaRepositorio = RespuestaConsultaRepositorio<PerfilItemDto>.SinPaginacion(perfilesEsperados);

        _mockListarPerfilesCasoDeUso
            .Setup(c => c.EjecutarAsync(
                null,
                true,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaRepositorio);

        // Act
        var resultado = await _controlador.ListarPerfiles(ventas: true);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<List<PerfilItemDto>>>(okResult.Value);
        Assert.NotNull(respuesta);
        Assert.True(respuesta.Success);
        Assert.Equal(200, respuesta.StatusCode);
        Assert.NotNull(respuesta.Data);
        Assert.Single(respuesta.Data);
        _mockListarPerfilesCasoDeUso.Verify(
            c => c.EjecutarAsync(
                null,
                true,
                null,
                null,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ListarPerfiles_ConFiltroVentasFalse_NoDeberiaFiltrarPorVentas()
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

        var respuestaRepositorio = RespuestaConsultaRepositorio<PerfilItemDto>.SinPaginacion(perfilesEsperados);

        _mockListarPerfilesCasoDeUso
            .Setup(c => c.EjecutarAsync(
                null,
                false,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaRepositorio);

        // Act
        var resultado = await _controlador.ListarPerfiles(ventas: false);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<List<PerfilItemDto>>>(okResult.Value);
        Assert.NotNull(respuesta);
        Assert.True(respuesta.Success);
        Assert.Equal(200, respuesta.StatusCode);
        Assert.NotNull(respuesta.Data);
        Assert.Single(respuesta.Data);
        _mockListarPerfilesCasoDeUso.Verify(
            c => c.EjecutarAsync(
                null,
                false,
                null,
                null,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ListarPerfiles_ConFiltrosCombinados_DeberiaAplicarTodosLosFiltros()
    {
        // Arrange
        var idCompania = Guid.NewGuid();
        var pagina = 1;
        var tamanoPagina = 10;
        var totalRegistros = 5;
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

        var respuestaRepositorio = RespuestaConsultaRepositorio<PerfilItemDto>.ConPaginacion(
            datos: perfilesEsperados,
            totalRegistros: totalRegistros,
            pagina: pagina,
            tamanoPagina: tamanoPagina);

        _mockListarPerfilesCasoDeUso
            .Setup(c => c.EjecutarAsync(
                idCompania,
                true,
                pagina,
                tamanoPagina,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaRepositorio);

        // Act
        var resultado = await _controlador.ListarPerfiles(
            idCompania: idCompania,
            ventas: true,
            pagina: pagina,
            tamanoPagina: tamanoPagina);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<DatosPaginados<PerfilItemDto>>>(okResult.Value);
        Assert.NotNull(respuesta);
        Assert.True(respuesta.Success);
        Assert.Equal(200, respuesta.StatusCode);
        Assert.NotNull(respuesta.Data);
        Assert.Equal(pagina, respuesta.Data.Pagina);
        Assert.Equal(tamanoPagina, respuesta.Data.TamanoPagina);
        Assert.Equal(totalRegistros, respuesta.Data.TotalRegistros);
        Assert.NotNull(respuesta.Data.Datos);
        Assert.Single(respuesta.Data.Datos);
        Assert.Equal(idCompania, respuesta.Data.Datos[0].IdCompania);
        _mockListarPerfilesCasoDeUso.Verify(
            c => c.EjecutarAsync(
                idCompania,
                true,
                pagina,
                tamanoPagina,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ListarPerfiles_ConExcepcionDeValidacion_DeberiaRetornarBadRequestYLoguear()
    {
        // Arrange
        var excepcionEsperada = new ArgumentException("Error de validación");

        _mockListarPerfilesCasoDeUso
            .Setup(c => c.EjecutarAsync(
                null,
                null,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcionEsperada);

        // Act
        var resultado = await _controlador.ListarPerfiles();

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi>(badRequestResult.Value);
        Assert.NotNull(respuesta);
        Assert.False(respuesta.Success);
        Assert.Equal(400, respuesta.StatusCode);
        Assert.Equal("Error de validación", respuesta.Message);
        _mockLoggerEventGrid.Verify(
            l => l.Error(
                "Error de validación en listado de perfiles",
                excepcionEsperada),
            Times.Once);
    }

    [Fact]
    public async Task ListarPerfiles_ConErrorOperacionException_DeberiaRetornarInternalServerErrorYLoguear()
    {
        // Arrange
        var excepcionEsperada = new ErrorOperacionException("Error al consultar los perfiles del sistema");

        _mockListarPerfilesCasoDeUso
            .Setup(c => c.EjecutarAsync(
                null,
                null,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcionEsperada);

        // Act
        var resultado = await _controlador.ListarPerfiles();

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
        var respuesta = Assert.IsType<RespuestaApi>(objectResult.Value);
        Assert.NotNull(respuesta);
        Assert.False(respuesta.Success);
        Assert.Equal(500, respuesta.StatusCode);
        _mockLoggerEventGrid.Verify(
            l => l.Error(
                "Error al listar perfiles",
                excepcionEsperada),
            Times.Once);
    }

    [Fact]
    public async Task ListarPerfiles_ConExcepcionGenerica_DeberiaRetornarInternalServerErrorYLoguear()
    {
        // Arrange
        var excepcionEsperada = new Exception("Error inesperado");

        _mockListarPerfilesCasoDeUso
            .Setup(c => c.EjecutarAsync(
                null,
                null,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcionEsperada);

        // Act
        var resultado = await _controlador.ListarPerfiles();

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
        var respuesta = Assert.IsType<RespuestaApi>(objectResult.Value);
        Assert.NotNull(respuesta);
        Assert.False(respuesta.Success);
        Assert.Equal(500, respuesta.StatusCode);
        _mockLoggerEventGrid.Verify(
            l => l.Error(
                "Error al listar perfiles",
                excepcionEsperada),
            Times.Once);
    }
}
