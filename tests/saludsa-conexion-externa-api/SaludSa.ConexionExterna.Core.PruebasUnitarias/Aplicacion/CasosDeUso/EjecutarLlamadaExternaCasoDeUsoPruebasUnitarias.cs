using Moq;
using SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.PruebasUnitarias.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="EjecutarLlamadaExternaCasoDeUso"/>.
/// </summary>
public class EjecutarLlamadaExternaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IClienteHttpExterno> _mockClienteHttpExterno;
    private readonly EjecutarLlamadaExternaCasoDeUso _casoDeUso;

    public EjecutarLlamadaExternaCasoDeUsoPruebasUnitarias()
    {
        _mockClienteHttpExterno = new Mock<IClienteHttpExterno>();
        _casoDeUso = new EjecutarLlamadaExternaCasoDeUso(_mockClienteHttpExterno.Object);
    }

    [Fact]
    public void Constructor_ConClienteHttpExternoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EjecutarLlamadaExternaCasoDeUso(null!));

        Assert.Equal("clienteHttpExterno", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarRespuestaDelCliente()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "https://api.ejemplo.com/recurso",
            Metodo = "GET",
            TimeoutSegundos = 30
        };

        var respuestaEsperada = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = System.Text.Encoding.UTF8.GetBytes("{\"mensaje\":\"exito\"}"),
            TipoContenido = "application/json",
            Encabezados = new Dictionary<string, string>
            {
                { "Content-Type", "application/json" }
            }
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(
                It.Is<LlamadaExternaRequest>(r => r.Url == request.Url && r.Metodo == request.Metodo),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaEsperada);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(request, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(respuestaEsperada.CodigoEstado, resultado.CodigoEstado);
        Assert.Equal(respuestaEsperada.TipoContenido, resultado.TipoContenido);
        Assert.Equal(respuestaEsperada.Contenido, resultado.Contenido);
        Assert.Equal(respuestaEsperada.Encabezados.Count, resultado.Encabezados.Count);

        _mockClienteHttpExterno.Verify(
            c => c.EjecutarAsync(
                It.Is<LlamadaExternaRequest>(r => r.Url == request.Url && r.Metodo == request.Metodo),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConRequestCompleto_DeberiaPasarTodosLosParametros()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "https://api.ejemplo.com/recurso",
            Metodo = "POST",
            Cuerpo = "{\"data\":\"test\"}",
            ContentType = "application/json",
            Encabezados = new Dictionary<string, string>
            {
                { "Authorization", "Bearer token123" },
                { "X-Custom-Header", "valor" }
            },
            TimeoutSegundos = 60
        };

        var respuestaEsperada = new LlamadaExternaRespuesta
        {
            CodigoEstado = 201,
            Contenido = Array.Empty<byte>(),
            TipoContenido = "application/json"
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(
                It.Is<LlamadaExternaRequest>(r =>
                    r.Url == request.Url &&
                    r.Metodo == request.Metodo &&
                    r.Cuerpo == request.Cuerpo &&
                    r.ContentType == request.ContentType &&
                    r.TimeoutSegundos == request.TimeoutSegundos &&
                    r.Encabezados != null &&
                    r.Encabezados.ContainsKey("Authorization") &&
                    r.Encabezados["Authorization"] == "Bearer token123"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaEsperada);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(request, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(respuestaEsperada.CodigoEstado, resultado.CodigoEstado);

        _mockClienteHttpExterno.Verify(
            c => c.EjecutarAsync(
                It.IsAny<LlamadaExternaRequest>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConCancellationToken_DeberiaPasarloAlCliente()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "https://api.ejemplo.com/recurso",
            Metodo = "GET"
        };

        var cancellationToken = new CancellationTokenSource().Token;
        var respuestaEsperada = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = Array.Empty<byte>()
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(
                It.IsAny<LlamadaExternaRequest>(),
                cancellationToken))
            .ReturnsAsync(respuestaEsperada);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(request, cancellationToken);

        // Assert
        Assert.NotNull(resultado);
        _mockClienteHttpExterno.Verify(
            c => c.EjecutarAsync(
                It.IsAny<LlamadaExternaRequest>(),
                cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelCliente_DeberiaPropagarla()
    {
        // Arrange
        var request = new LlamadaExternaRequest
        {
            Url = "https://api.ejemplo.com/recurso",
            Metodo = "GET"
        };

        var excepcionEsperada = new InvalidOperationException("Error de conexión");

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(
                It.IsAny<LlamadaExternaRequest>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcionEsperada);

        // Act & Assert
        var excepcion = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(request, CancellationToken.None));

        Assert.Equal(excepcionEsperada.Message, excepcion.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConRequestNull_DeberiaPropagarExcepcionDelCliente()
    {
        // Arrange
        LlamadaExternaRequest request = null!;

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(
                It.IsAny<LlamadaExternaRequest>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentNullException("request"));

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _casoDeUso.EjecutarAsync(request, CancellationToken.None));
    }
}
