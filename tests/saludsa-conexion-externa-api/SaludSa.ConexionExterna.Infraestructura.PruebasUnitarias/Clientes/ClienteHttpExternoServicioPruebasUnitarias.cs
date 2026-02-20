using System.Net;
using System.Net.Http;
using System.Text;
using Moq;
using Moq.Protected;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Infraestructura.Clientes;

namespace SaludSa.ConexionExterna.Infraestructura.PruebasUnitarias.Clientes;

/// <summary>
/// Pruebas unitarias para <see cref="ClienteHttpExternoServicio"/>.
/// </summary>
public class ClienteHttpExternoServicioPruebasUnitarias
{
    private readonly Mock<IHttpClientFactory> _mockHttpClientFactory;
    private readonly ClienteHttpExternoServicio _servicio;

    public ClienteHttpExternoServicioPruebasUnitarias()
    {
        _mockHttpClientFactory = new Mock<IHttpClientFactory>();
        _servicio = new ClienteHttpExternoServicio(_mockHttpClientFactory.Object);
    }

    [Fact]
    public void Constructor_ConHttpClientFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ClienteHttpExternoServicio(null!));

        Assert.Equal("httpClientFactory", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConRequestGetExitoso_DeberiaRetornarRespuestaCorrecta()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "https://api.ejemplo.com/recurso",
            Metodo = "GET",
            TimeoutSegundos = 30
        };

        var contenidoEsperado = "{\"mensaje\":\"exito\"}";
        var respuestaHttp = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent(contenidoEsperado, Encoding.UTF8, "application/json")
        };
        respuestaHttp.Headers.Add("X-Custom-Header", "valor");

        var handler = CrearHttpMessageHandler(respuestaHttp);
        var httpClient = new HttpClient(handler.Object);
        _mockHttpClientFactory
            .Setup(f => f.CreateClient("ConexionExterna"))
            .Returns(httpClient);

        // Act
        var resultado = await _servicio.EjecutarAsync(request, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(200, resultado.CodigoEstado);
        Assert.Equal("application/json", resultado.TipoContenido);
        Assert.Equal(contenidoEsperado, Encoding.UTF8.GetString(resultado.Contenido));
        Assert.Contains("X-Custom-Header", resultado.Encabezados.Keys);

        handler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req =>
                req.Method == HttpMethod.Get &&
                req.RequestUri!.ToString() == request.Url),
            ItExpr.IsAny<CancellationToken>());
    }

    [Fact]
    public async Task EjecutarAsync_ConRequestPostConCuerpo_DeberiaIncluirCuerpoEnRequest()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "https://api.ejemplo.com/recurso",
            Metodo = "POST",
            Cuerpo = "{\"data\":\"test\"}",
            ContentType = "application/json",
            TimeoutSegundos = 30
        };

        var respuestaHttp = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.Created,
            Content = new StringContent("{\"id\":123}", Encoding.UTF8, "application/json")
        };

        var handler = CrearHttpMessageHandler(respuestaHttp);
        var httpClient = new HttpClient(handler.Object);
        _mockHttpClientFactory
            .Setup(f => f.CreateClient("ConexionExterna"))
            .Returns(httpClient);

        // Act
        var resultado = await _servicio.EjecutarAsync(request, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(201, resultado.CodigoEstado);

        handler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req =>
                req.Method == HttpMethod.Post &&
                req.Content != null &&
                req.Content.Headers.ContentType!.MediaType == "application/json"),
            ItExpr.IsAny<CancellationToken>());
    }

    [Fact]
    public async Task EjecutarAsync_ConEncabezados_DeberiaIncluirEncabezadosEnRequest()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "https://api.ejemplo.com/recurso",
            Metodo = "GET",
            Encabezados = new Dictionary<string, string>
            {
                { "Authorization", "Bearer token123" },
                { "X-Custom-Header", "valor" }
            },
            TimeoutSegundos = 30
        };

        var respuestaHttp = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        };

        var handler = CrearHttpMessageHandler(respuestaHttp);
        var httpClient = new HttpClient(handler.Object);
        _mockHttpClientFactory
            .Setup(f => f.CreateClient("ConexionExterna"))
            .Returns(httpClient);

        // Act
        var resultado = await _servicio.EjecutarAsync(request, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado);
        handler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req =>
                req.Headers.Contains("Authorization") &&
                req.Headers.Contains("X-Custom-Header")),
            ItExpr.IsAny<CancellationToken>());
    }

    [Fact]
    public async Task EjecutarAsync_ConMetodosDiferentes_DeberiaUsarMetodoCorrecto()
    {
        // Arrange
        var metodos = new[] { "GET", "POST", "PUT", "DELETE", "PATCH", "HEAD", "OPTIONS" };
        var metodosHttp = new[] { HttpMethod.Get, HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete, HttpMethod.Patch, HttpMethod.Head, HttpMethod.Options };

        for (int i = 0; i < metodos.Length; i++)
        {
            var request = new LlamadaExternaRequest
            {
                Url = "https://api.ejemplo.com/recurso",
                Metodo = metodos[i],
                TimeoutSegundos = 30
            };

            var respuestaHttp = new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent("{}", Encoding.UTF8, "application/json")
            };

            var handler = CrearHttpMessageHandler(respuestaHttp);
            var httpClient = new HttpClient(handler.Object);
            _mockHttpClientFactory
                .Setup(f => f.CreateClient("ConexionExterna"))
                .Returns(httpClient);

            // Act
            await _servicio.EjecutarAsync(request, CancellationToken.None);

            // Assert
            handler.Protected().Verify(
                "SendAsync",
                Times.Once(),
                ItExpr.Is<HttpRequestMessage>(req => req.Method == metodosHttp[i]),
                ItExpr.IsAny<CancellationToken>());
        }
    }

    [Fact]
    public async Task EjecutarAsync_ConMetodoInvalido_DeberiaUsarGetPorDefecto()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "https://api.ejemplo.com/recurso",
            Metodo = "INVALIDO",
            TimeoutSegundos = 30
        };

        var respuestaHttp = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        };

        var handler = CrearHttpMessageHandler(respuestaHttp);
        var httpClient = new HttpClient(handler.Object);
        _mockHttpClientFactory
            .Setup(f => f.CreateClient("ConexionExterna"))
            .Returns(httpClient);

        // Act
        await _servicio.EjecutarAsync(request, CancellationToken.None);

        // Assert
        handler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get),
            ItExpr.IsAny<CancellationToken>());
    }

    [Fact]
    public async Task EjecutarAsync_ConTimeoutPersonalizado_DeberiaConfigurarTimeout()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "https://api.ejemplo.com/recurso",
            Metodo = "GET",
            TimeoutSegundos = 60
        };

        var respuestaHttp = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        };

        var handler = CrearHttpMessageHandler(respuestaHttp);
        var httpClient = new HttpClient(handler.Object);
        _mockHttpClientFactory
            .Setup(f => f.CreateClient("ConexionExterna"))
            .Returns(httpClient);

        // Act
        await _servicio.EjecutarAsync(request, CancellationToken.None);

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(60), httpClient.Timeout);
    }

    [Fact]
    public async Task EjecutarAsync_ConTimeoutFueraDeRango_DeberiaLimitarTimeout()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "https://api.ejemplo.com/recurso",
            Metodo = "GET",
            TimeoutSegundos = 500 // Mayor a 300, debería limitarse
        };

        var respuestaHttp = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        };

        var handler = CrearHttpMessageHandler(respuestaHttp);
        var httpClient = new HttpClient(handler.Object);
        _mockHttpClientFactory
            .Setup(f => f.CreateClient("ConexionExterna"))
            .Returns(httpClient);

        // Act
        await _servicio.EjecutarAsync(request, CancellationToken.None);

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(300), httpClient.Timeout);
    }

    [Fact]
    public async Task EjecutarAsync_ConTimeoutMenorAUno_DeberiaUsarMinimo()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "https://api.ejemplo.com/recurso",
            Metodo = "GET",
            TimeoutSegundos = 0 // Menor a 1, debería usar mínimo
        };

        var respuestaHttp = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        };

        var handler = CrearHttpMessageHandler(respuestaHttp);
        var httpClient = new HttpClient(handler.Object);
        _mockHttpClientFactory
            .Setup(f => f.CreateClient("ConexionExterna"))
            .Returns(httpClient);

        // Act
        await _servicio.EjecutarAsync(request, CancellationToken.None);

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(1), httpClient.Timeout);
    }

    [Fact]
    public async Task EjecutarAsync_ConUrlInvalida_DeberiaLanzarArgumentException()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "url-invalida-sin-protocolo",
            Metodo = "GET",
            TimeoutSegundos = 30
        };

        // Act & Assert
        var excepcion = await Assert.ThrowsAsync<ArgumentException>(() =>
            _servicio.EjecutarAsync(request, CancellationToken.None));

        Assert.Contains("URL debe ser absoluta", excepcion.Message);
        Assert.Equal("request", excepcion.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConUrlNoHttp_DeberiaLanzarArgumentException()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "ftp://archivo.com/recurso",
            Metodo = "GET",
            TimeoutSegundos = 30
        };

        // Act & Assert
        var excepcion = await Assert.ThrowsAsync<ArgumentException>(() =>
            _servicio.EjecutarAsync(request, CancellationToken.None));

        Assert.Contains("protocolo http o https", excepcion.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConErrorHttp_DeberiaRetornarCodigoDeError()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "https://api.ejemplo.com/recurso",
            Metodo = "GET",
            TimeoutSegundos = 30
        };

        var respuestaHttp = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.InternalServerError,
            Content = new StringContent("Error interno", Encoding.UTF8, "text/plain")
        };

        var handler = CrearHttpMessageHandler(respuestaHttp);
        var httpClient = new HttpClient(handler.Object);
        _mockHttpClientFactory
            .Setup(f => f.CreateClient("ConexionExterna"))
            .Returns(httpClient);

        // Act
        var resultado = await _servicio.EjecutarAsync(request, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(500, resultado.CodigoEstado);
        Assert.Equal("Error interno", Encoding.UTF8.GetString(resultado.Contenido));
    }

    [Fact]
    public async Task EjecutarAsync_ConEncabezadosHopByHop_DeberiaExcluirlosDeRespuesta()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "https://api.ejemplo.com/recurso",
            Metodo = "GET",
            TimeoutSegundos = 30
        };

        var respuestaHttp = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        };
        respuestaHttp.Headers.Add("Connection", "keep-alive");
        respuestaHttp.Headers.Add("Transfer-Encoding", "chunked");
        respuestaHttp.Headers.Add("X-Custom-Header", "valor");

        var handler = CrearHttpMessageHandler(respuestaHttp);
        var httpClient = new HttpClient(handler.Object);
        _mockHttpClientFactory
            .Setup(f => f.CreateClient("ConexionExterna"))
            .Returns(httpClient);

        // Act
        var resultado = await _servicio.EjecutarAsync(request, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado);
        Assert.DoesNotContain("Connection", resultado.Encabezados.Keys);
        Assert.DoesNotContain("Transfer-Encoding", resultado.Encabezados.Keys);
        Assert.Contains("X-Custom-Header", resultado.Encabezados.Keys);
    }

    [Fact]
    public async Task EjecutarAsync_ConCancellationTokenCancelado_DeberiaPropagarlo()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "https://api.ejemplo.com/recurso",
            Metodo = "GET",
            TimeoutSegundos = 30
        };

        var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        var handler = CrearHttpMessageHandler(null, true);
        var httpClient = new HttpClient(handler.Object);
        _mockHttpClientFactory
            .Setup(f => f.CreateClient("ConexionExterna"))
            .Returns(httpClient);

        // Act & Assert
        await Assert.ThrowsAsync<TaskCanceledException>(() =>
            _servicio.EjecutarAsync(request, cancellationTokenSource.Token));
    }

    private static Mock<HttpMessageHandler> CrearHttpMessageHandler(
        HttpResponseMessage? respuesta = null,
        bool lanzarCancelacion = false)
    {
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync((HttpRequestMessage req, CancellationToken ct) =>
            {
                if (lanzarCancelacion)
                {
                    ct.ThrowIfCancellationRequested();
                }
                return respuesta ?? new HttpResponseMessage { StatusCode = HttpStatusCode.OK };
            });

        return handler;
    }
}
