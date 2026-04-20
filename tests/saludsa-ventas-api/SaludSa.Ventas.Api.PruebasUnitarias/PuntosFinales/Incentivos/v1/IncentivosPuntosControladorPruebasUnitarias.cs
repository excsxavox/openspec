using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PruebasUnitarias.PuntosFinales.Incentivos.v1;

/// <summary>
/// Pruebas unitarias para <see cref="IncentivosPuntosControlador"/> (resumen por mes, detalle listado, detalle por persona).
/// </summary>
public class IncentivosPuntosControladorPruebasUnitarias
{
    private static readonly List<PerfilIncentivoExportacionEntrada> PerfilesValidosPrueba = new()
    {
        new()
        {
            IdPerfil = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6"),
            CodigoPerfil = "VENDEDOR"
        }
    };

    private static readonly DateTime InicioMes = new(2024, 5, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FinMes = new(2024, 5, 31, 0, 0, 0, DateTimeKind.Utc);

    private static IncentivosPuntosControlador CrearControlador(
        IConsultarIncentivosPuntosCasoDeUso? casoDeUso = null,
        ILoggerPort? logger = null)
    {
        var ctrl = new IncentivosPuntosControlador(
            logger ?? Mock.Of<ILoggerPort>(),
            casoDeUso ?? Mock.Of<IConsultarIncentivosPuntosCasoDeUso>())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
        return ctrl;
    }

    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new IncentivosPuntosControlador(Mock.Of<ILoggerPort>(), null!));
        Assert.Equal("consultarIncentivosPuntosCasoDeUso", ex.ParamName);
    }

    [Fact]
    public async Task ConsultarResumenPorMes_ConRequestNull_DeberiaUsarDefectoYLlamarCasoDeUso()
    {
        var respuesta = RespuestaConsultaRepositorio<IncentivosPuntosResumenMesFilaDto>.SinPaginacion(new List<IncentivosPuntosResumenMesFilaDto>());
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mock.Setup(x => x.ConsultarResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);
        var controlador = CrearControlador(mock.Object);

        var resultado = await controlador.ConsultarResumenPorMes(
            new ConsultarIncentivosPuntosSolicitudDto { Perfiles = PerfilesValidosPrueba },
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
        mock.Verify(x => x.ConsultarResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConsultarResumenPorMes_ConPaginacionIncompleta_DeberiaRetornarBadRequestSinLlamarCasoDeUso()
    {
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        var controlador = CrearControlador(mock.Object);
        var request = new ConsultarIncentivosPuntosSolicitudDto { Pagina = 1 };

        var resultado = await controlador.ConsultarResumenPorMes(request, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
        mock.Verify(x => x.ConsultarResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ConsultarResumenPorMes_ConSoloTamanoPagina_DeberiaRetornarBadRequest()
    {
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        var controlador = CrearControlador(mock.Object);
        var request = new ConsultarIncentivosPuntosSolicitudDto { TamanoPagina = 10 };

        var resultado = await controlador.ConsultarResumenPorMes(request, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
        mock.Verify(x => x.ConsultarResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ConsultarResumenPorMes_Exitoso_DeberiaRetornarOk()
    {
        var respuesta = RespuestaConsultaRepositorio<IncentivosPuntosResumenMesFilaDto>.SinPaginacion(new List<IncentivosPuntosResumenMesFilaDto>());
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mock.Setup(x => x.ConsultarResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);
        var controlador = CrearControlador(mock.Object);
        var request = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Perfiles = PerfilesValidosPrueba
        };

        var resultado = await controlador.ConsultarResumenPorMes(request, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.Equal(200, ok.StatusCode);
    }

    [Fact]
    public async Task ConsultarResumenPorMes_ConIdCompaniaSinCompaniaId_DeberiaNormalizarAntesDelCasoDeUso()
    {
        var idCompania = Guid.NewGuid().ToString();
        var respuesta = RespuestaConsultaRepositorio<IncentivosPuntosResumenMesFilaDto>.SinPaginacion(new List<IncentivosPuntosResumenMesFilaDto>());
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mock.Setup(x => x.ConsultarResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);
        var controlador = CrearControlador(mock.Object);
        var request = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = string.Empty,
            IdCompania = idCompania,
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Perfiles = PerfilesValidosPrueba
        };

        await controlador.ConsultarResumenPorMes(request, CancellationToken.None);

        mock.Verify(x => x.ConsultarResumenPorMesAsync(
            It.Is<ConsultarIncentivosPuntosSolicitudDto>(s => s.CompaniaId == idCompania && s.IdCompania == idCompania),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConsultarResumenPorMes_CasoDeUsoLanzaInvalidOperationException_DeberiaRetornarBadRequest()
    {
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mock.Setup(x => x.ConsultarResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("validación"));
        var controlador = CrearControlador(mock.Object);
        var request = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Perfiles = PerfilesValidosPrueba
        };

        var resultado = await controlador.ConsultarResumenPorMes(request, CancellationToken.None);

        var bad = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.Equal(400, bad.StatusCode);
    }

    [Fact]
    public async Task ConsultarResumenPorMes_CasoDeUsoLanzaUnauthorizedAccessException_DeberiaRetornarBadRequest()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mock.Setup(x => x.ConsultarResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("no"));
        var controlador = CrearControlador(mock.Object, mockLogger.Object);
        var request = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Perfiles = PerfilesValidosPrueba
        };

        var resultado = await controlador.ConsultarResumenPorMes(request, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
        mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<UnauthorizedAccessException>(), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarResumenPorMes_CasoDeUsoLanzaExcepcionGenerica_DeberiaRetornarErrorInterno()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mock.Setup(x => x.ConsultarResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("fallo"));
        var controlador = CrearControlador(mock.Object, mockLogger.Object);
        var request = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Perfiles = PerfilesValidosPrueba
        };

        var resultado = await controlador.ConsultarResumenPorMes(request, CancellationToken.None);

        var obj = Assert.IsAssignableFrom<ObjectResult>(resultado);
        Assert.Equal(500, obj.StatusCode);
        mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<Exception>(), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarDetalleListado_ConRequestNull_DeberiaUsarDefectoYLlamarCasoDeUso()
    {
        var respuesta = RespuestaConsultaRepositorio<IncentivosPuntosDetalleListadoFilaDto>.SinPaginacion(new List<IncentivosPuntosDetalleListadoFilaDto>());
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mock.Setup(x => x.ConsultarDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);
        var controlador = CrearControlador(mock.Object);

        var resultado = await controlador.ConsultarDetalleListado(
            new ConsultarIncentivosPuntosSolicitudDto { Perfiles = PerfilesValidosPrueba },
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
        mock.Verify(x => x.ConsultarDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConsultarDetalleListado_CasoDeUsoLanzaUnauthorizedAccessException_DeberiaRetornarBadRequest()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mock.Setup(x => x.ConsultarDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("x"));
        var controlador = CrearControlador(mock.Object, mockLogger.Object);
        var request = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Perfiles = PerfilesValidosPrueba
        };

        var resultado = await controlador.ConsultarDetalleListado(request, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
        mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<UnauthorizedAccessException>(), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarDetalleListado_ConPaginacionIncompleta_DeberiaRetornarBadRequest()
    {
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        var controlador = CrearControlador(mock.Object);
        var request = new ConsultarIncentivosPuntosSolicitudDto { Pagina = 2 };

        var resultado = await controlador.ConsultarDetalleListado(request, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
        mock.Verify(x => x.ConsultarDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ConsultarDetalleListado_Exitoso_DeberiaRetornarOk()
    {
        var respuesta = RespuestaConsultaRepositorio<IncentivosPuntosDetalleListadoFilaDto>.SinPaginacion(new List<IncentivosPuntosDetalleListadoFilaDto>());
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mock.Setup(x => x.ConsultarDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);
        var controlador = CrearControlador(mock.Object);
        var request = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Perfiles = PerfilesValidosPrueba
        };

        var resultado = await controlador.ConsultarDetalleListado(request, CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
        mock.Verify(x => x.ConsultarDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConsultarDetalleListado_ConCompaniaIdVaciaEIdCompania_DeberiaSincronizar()
    {
        var id = Guid.NewGuid().ToString();
        var respuesta = RespuestaConsultaRepositorio<IncentivosPuntosDetalleListadoFilaDto>.SinPaginacion(new List<IncentivosPuntosDetalleListadoFilaDto>());
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mock.Setup(x => x.ConsultarDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);
        var controlador = CrearControlador(mock.Object);
        var request = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = string.Empty,
            IdCompania = id,
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Perfiles = PerfilesValidosPrueba
        };

        await controlador.ConsultarDetalleListado(request, CancellationToken.None);

        mock.Verify(x => x.ConsultarDetalleListadoAsync(
            It.Is<ConsultarIncentivosPuntosSolicitudDto>(s => s.CompaniaId == id),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConsultarDetalleListado_InvalidOperationException_DeberiaRetornarBadRequest()
    {
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mock.Setup(x => x.ConsultarDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("x"));
        var controlador = CrearControlador(mock.Object);
        var request = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Perfiles = PerfilesValidosPrueba
        };

        var resultado = await controlador.ConsultarDetalleListado(request, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task ConsultarDetallePorPersona_ConRequestNull_DeberiaUsarDefectoYLlamarCasoDeUso()
    {
        var respuesta = RespuestaConsultaRepositorio<IncentivosPuntosDetallePorPersonaDto>.SinPaginacion(new List<IncentivosPuntosDetallePorPersonaDto>());
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mock.Setup(x => x.ConsultarDetallePorPersonaAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);
        var controlador = CrearControlador(mock.Object);

        var resultado = await controlador.ConsultarDetallePorPersona(
            new ConsultarIncentivosPuntosSolicitudDto { Perfiles = PerfilesValidosPrueba },
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
        mock.Verify(x => x.ConsultarDetallePorPersonaAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConsultarDetallePorPersona_CasoDeUsoLanzaInvalidOperationException_DeberiaRetornarBadRequest()
    {
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mock.Setup(x => x.ConsultarDetallePorPersonaAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("detalle"));
        var controlador = CrearControlador(mock.Object);
        var request = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Perfiles = PerfilesValidosPrueba
        };

        var resultado = await controlador.ConsultarDetallePorPersona(request, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task ConsultarDetallePorPersona_CasoDeUsoLanzaExcepcionGenerica_DeberiaRetornarErrorInterno()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mock.Setup(x => x.ConsultarDetallePorPersonaAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("error"));
        var controlador = CrearControlador(mock.Object, mockLogger.Object);
        var request = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Perfiles = PerfilesValidosPrueba
        };

        var resultado = await controlador.ConsultarDetallePorPersona(request, CancellationToken.None);

        var obj = Assert.IsAssignableFrom<ObjectResult>(resultado);
        Assert.Equal(500, obj.StatusCode);
    }

    [Fact]
    public async Task ConsultarDetallePorPersona_ConPaginacionIncompleta_DeberiaRetornarBadRequest()
    {
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        var controlador = CrearControlador(mock.Object);
        var request = new ConsultarIncentivosPuntosSolicitudDto { TamanoPagina = 5 };

        var resultado = await controlador.ConsultarDetallePorPersona(request, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
        mock.Verify(x => x.ConsultarDetallePorPersonaAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ConsultarDetallePorPersona_Exitoso_DeberiaRetornarOk()
    {
        var respuesta = RespuestaConsultaRepositorio<IncentivosPuntosDetallePorPersonaDto>.SinPaginacion(new List<IncentivosPuntosDetallePorPersonaDto>());
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mock.Setup(x => x.ConsultarDetallePorPersonaAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);
        var controlador = CrearControlador(mock.Object);
        var request = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Perfiles = PerfilesValidosPrueba,
            Vendedores = new List<string> { Guid.NewGuid().ToString() }
        };

        var resultado = await controlador.ConsultarDetallePorPersona(request, CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
        mock.Verify(x => x.ConsultarDetallePorPersonaAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConsultarDetalleListado_ConSoloCompaniaIdSinIdCompania_DeberiaCopiarCompaniaAIdCompania()
    {
        var compania = Guid.NewGuid().ToString();
        var respuesta = RespuestaConsultaRepositorio<IncentivosPuntosDetalleListadoFilaDto>.SinPaginacion(new List<IncentivosPuntosDetalleListadoFilaDto>());
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mock.Setup(x => x.ConsultarDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);
        var controlador = CrearControlador(mock.Object);
        var request = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = compania,
            IdCompania = null,
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Perfiles = PerfilesValidosPrueba
        };

        await controlador.ConsultarDetalleListado(request, CancellationToken.None);

        mock.Verify(x => x.ConsultarDetalleListadoAsync(
            It.Is<ConsultarIncentivosPuntosSolicitudDto>(s => s.IdCompania == compania),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConsultarDetallePorPersona_ConSoloCompaniaIdEIdCompaniaVacio_DeberiaCopiarCompaniaAId()
    {
        var compania = Guid.NewGuid().ToString();
        var respuesta = RespuestaConsultaRepositorio<IncentivosPuntosDetallePorPersonaDto>.SinPaginacion(new List<IncentivosPuntosDetallePorPersonaDto>());
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mock.Setup(x => x.ConsultarDetallePorPersonaAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);
        var controlador = CrearControlador(mock.Object);
        var request = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = compania,
            IdCompania = null,
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Perfiles = PerfilesValidosPrueba,
            Gerentes = new List<string> { Guid.NewGuid().ToString() }
        };

        await controlador.ConsultarDetallePorPersona(request, CancellationToken.None);

        mock.Verify(x => x.ConsultarDetallePorPersonaAsync(
            It.Is<ConsultarIncentivosPuntosSolicitudDto>(s => s.IdCompania == compania && s.CompaniaId == compania),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConsultarDetalleListado_CasoDeUsoLanzaValidacionDominioException_DeberiaRetornarErrorInterno()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mock.Setup(x => x.ConsultarDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ValidacionDominioException("Fechas inválidas"));
        var controlador = CrearControlador(mock.Object, mockLogger.Object);
        var request = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Perfiles = PerfilesValidosPrueba
        };

        var resultado = await controlador.ConsultarDetalleListado(request, CancellationToken.None);

        var obj = Assert.IsAssignableFrom<ObjectResult>(resultado);
        Assert.Equal(500, obj.StatusCode);
    }

    [Fact]
    public async Task ConsultarDetallePorPersona_UnauthorizedAccessException_DeberiaRetornarBadRequest()
    {
        var mock = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mock.Setup(x => x.ConsultarDetallePorPersonaAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException());
        var controlador = CrearControlador(mock.Object);
        var request = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Perfiles = PerfilesValidosPrueba
        };

        var resultado = await controlador.ConsultarDetallePorPersona(request, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }
}
