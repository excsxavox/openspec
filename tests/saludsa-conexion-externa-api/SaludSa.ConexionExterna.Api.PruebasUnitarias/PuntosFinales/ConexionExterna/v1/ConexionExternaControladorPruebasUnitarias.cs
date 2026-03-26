using System.Net;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.ConexionExterna.Api.PuntosFinales.ConexionExterna.v1;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Api.PruebasUnitarias.PuntosFinales.ConexionExterna.v1;

/// <summary>
/// Pruebas unitarias para <see cref="ConexionExternaControlador"/>.
/// </summary>
public class ConexionExternaControladorPruebasUnitarias
{
    private readonly Mock<IEjecutarLlamadaExternaCasoDeUso> _mockCasoDeUso;
    private readonly ConexionExternaControlador _controlador;
    private readonly DefaultHttpContext _httpContext;

    public ConexionExternaControladorPruebasUnitarias()
    {
        _mockCasoDeUso = new Mock<IEjecutarLlamadaExternaCasoDeUso>();
        _httpContext = new DefaultHttpContext();
        _controlador = new ConexionExternaControlador(_mockCasoDeUso.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = _httpContext
            }
        };
    }

    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConexionExternaControlador(null!));

        Assert.Equal("ejecutarLlamadaExternaCasoDeUso", ex.ParamName);
    }

    [Fact]
    public async Task LlamarEndpointExterno_ConRequestValido_DeberiaRetornarRespuestaExterna()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "https://api.ejemplo.com/recurso",
            Metodo = "GET",
            TimeoutSegundos = 30
        };

        var contenidoEsperado = Encoding.UTF8.GetBytes("{\"mensaje\":\"exito\"}");
        var respuestaEsperada = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = contenidoEsperado,
            TipoContenido = "application/json",
            Encabezados = new Dictionary<string, string>
            {
                { "X-Custom-Header", "valor" }
            }
        };

        _mockCasoDeUso
            .Setup(c => c.EjecutarAsync(
                It.Is<LlamadaExternaRequest>(r => r.Url == request.Url),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaEsperada);

        // Act
        var resultado = await _controlador.LlamarEndpointExterno(request, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado);
        var fileResult = Assert.IsAssignableFrom<FileResult>(resultado);
        Assert.Equal("application/json", fileResult.ContentType);
        Assert.Equal(200, _httpContext.Response.StatusCode);
        Assert.True(_httpContext.Response.Headers.ContainsKey("X-Custom-Header"));

        _mockCasoDeUso.Verify(
            c => c.EjecutarAsync(
                It.Is<LlamadaExternaRequest>(r => r.Url == request.Url),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task LlamarEndpointExterno_ConRequestNull_DeberiaRetornarBadRequest()
    {
        // Act
        var resultado = await _controlador.LlamarEndpointExterno(null!, CancellationToken.None);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(resultado);
        var problema = Assert.IsType<ProblemaValidacion>(badRequestResult.Value);
        Assert.Contains("cuerpo de la solicitud es requerido", problema.Mensaje);
    }

    [Fact]
    public async Task LlamarEndpointExterno_ConUrlVacia_DeberiaRetornarBadRequest()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "",
            Metodo = "GET"
        };

        // Act
        var resultado = await _controlador.LlamarEndpointExterno(request, CancellationToken.None);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(resultado);
        var problema = Assert.IsType<ProblemaValidacion>(badRequestResult.Value);
        Assert.Contains("'url' es requerida", problema.Mensaje);
    }

    [Fact]
    public async Task LlamarEndpointExterno_ConUrlInvalida_DeberiaRetornarBadRequest()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "url-invalida-sin-protocolo",
            Metodo = "GET"
        };

        // Act
        var resultado = await _controlador.LlamarEndpointExterno(request, CancellationToken.None);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(resultado);
        var problema = Assert.IsType<ProblemaValidacion>(badRequestResult.Value);
        Assert.Contains("URL debe ser absoluta", problema.Mensaje);
    }

    [Fact]
    public async Task LlamarEndpointExterno_ConUrlNoHttp_DeberiaRetornarBadRequest()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "ftp://archivo.com/recurso",
            Metodo = "GET"
        };

        // Act
        var resultado = await _controlador.LlamarEndpointExterno(request, CancellationToken.None);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(resultado);
        var problema = Assert.IsType<ProblemaValidacion>(badRequestResult.Value);
        Assert.Contains("protocolo http o https", problema.Mensaje);
    }

    [Fact]
    public async Task LlamarEndpointExterno_ConExcepcionArgumentException_DeberiaRetornarBadRequest()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "https://api.ejemplo.com/recurso",
            Metodo = "GET"
        };

        _mockCasoDeUso
            .Setup(c => c.EjecutarAsync(
                It.IsAny<LlamadaExternaRequest>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException("URL inválida"));

        // Act
        var resultado = await _controlador.LlamarEndpointExterno(request, CancellationToken.None);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(resultado);
        var problema = Assert.IsType<ProblemaValidacion>(badRequestResult.Value);
        Assert.Equal("URL inválida", problema.Mensaje);
    }

    [Fact]
    public async Task LlamarEndpointExterno_ConExcepcionHttpRequestException_DeberiaRetornarBadGateway()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "https://api.ejemplo.com/recurso",
            Metodo = "GET"
        };

        _mockCasoDeUso
            .Setup(c => c.EjecutarAsync(
                It.IsAny<LlamadaExternaRequest>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Error de conexión"));

        // Act
        var resultado = await _controlador.LlamarEndpointExterno(request, CancellationToken.None);

        // Assert
        var statusCodeResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(502, statusCodeResult.StatusCode);
        var problema = Assert.IsType<ProblemaError>(statusCodeResult.Value);
        Assert.Contains("Error al conectar", problema.Error);
    }

    [Fact]
    public async Task LlamarEndpointExterno_ConTaskCanceledException_DeberiaRetornarGatewayTimeout()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "https://api.ejemplo.com/recurso",
            Metodo = "GET"
        };

        _mockCasoDeUso
            .Setup(c => c.EjecutarAsync(
                It.IsAny<LlamadaExternaRequest>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TaskCanceledException());

        // Act
        var resultado = await _controlador.LlamarEndpointExterno(request, CancellationToken.None);

        // Assert
        var statusCodeResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(504, statusCodeResult.StatusCode);
        var problema = Assert.IsType<ProblemaError>(statusCodeResult.Value);
        Assert.Equal("Timeout", problema.Error);
    }

    [Fact]
    public async Task LlamarEndpointExterno_ConEncabezadosHopByHop_DeberiaExcluirlos()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "https://api.ejemplo.com/recurso",
            Metodo = "GET"
        };

        var respuestaEsperada = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = Array.Empty<byte>(),
            TipoContenido = "application/json",
            Encabezados = new Dictionary<string, string>
            {
                { "Connection", "keep-alive" },
                { "Transfer-Encoding", "chunked" },
                { "X-Custom-Header", "valor" }
            }
        };

        _mockCasoDeUso
            .Setup(c => c.EjecutarAsync(
                It.IsAny<LlamadaExternaRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaEsperada);

        // Act
        await _controlador.LlamarEndpointExterno(request, CancellationToken.None);

        // Assert
        Assert.False(_httpContext.Response.Headers.ContainsKey("Connection"));
        Assert.False(_httpContext.Response.Headers.ContainsKey("Transfer-Encoding"));
        Assert.True(_httpContext.Response.Headers.ContainsKey("X-Custom-Header"));
    }

    [Fact]
    public async Task LlamarEndpointExterno_ConTipoContenidoNull_DeberiaUsarOctetStream()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "https://api.ejemplo.com/recurso",
            Metodo = "GET"
        };

        var respuestaEsperada = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = Array.Empty<byte>(),
            TipoContenido = null
        };

        _mockCasoDeUso
            .Setup(c => c.EjecutarAsync(
                It.IsAny<LlamadaExternaRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaEsperada);

        // Act
        var resultado = await _controlador.LlamarEndpointExterno(request, CancellationToken.None);

        // Assert
        var fileResult = Assert.IsAssignableFrom<FileResult>(resultado);
        Assert.Equal("application/octet-stream", fileResult.ContentType);
    }

    [Fact]
    public async Task LlamarEndpointExterno_ConCodigoEstadoPersonalizado_DeberiaRetornarMismoCodigo()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "https://api.ejemplo.com/recurso",
            Metodo = "GET"
        };

        var respuestaEsperada = new LlamadaExternaRespuesta
        {
            CodigoEstado = 404,
            Contenido = Encoding.UTF8.GetBytes("Not Found"),
            TipoContenido = "text/plain"
        };

        _mockCasoDeUso
            .Setup(c => c.EjecutarAsync(
                It.IsAny<LlamadaExternaRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaEsperada);

        // Act
        await _controlador.LlamarEndpointExterno(request, CancellationToken.None);

        // Assert
        Assert.Equal(404, _httpContext.Response.StatusCode);
    }
}
