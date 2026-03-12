using System.Net;
using System.Text;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.IncentivoFunction.Application.Puertos;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Function;

namespace SaludSa.IncentivoFunction.Function.PruebasUnitarias;

/// <summary>
/// Pruebas unitarias para <see cref="FnIncentivo"/>.
/// </summary>
public class FnIncentivoPruebasUnitarias
{
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IConsultarIncentivosUseCase> _mockUseCase;
    private readonly FnIncentivo _fnIncentivo;
    private readonly FunctionContext _context;

    public FnIncentivoPruebasUnitarias()
    {
        _mockLogger = new Mock<ILoggerPort>();
        _mockUseCase = new Mock<IConsultarIncentivosUseCase>();
        _fnIncentivo = new FnIncentivo(_mockLogger.Object, _mockUseCase.Object);
        _context = Mock.Of<FunctionContext>(c =>
            c.CancellationToken == CancellationToken.None);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new FnIncentivo(null!, _mockUseCase.Object));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarUseCaseNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new FnIncentivo(_mockLogger.Object, null!));
        Assert.Equal("consultarUseCase", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerIncentivos_SinIdCompania_DeberiaRetornarBadRequest()
    {
        var request = new FakeHttpRequestData(_context, "");

        var response = await _fnIncentivo.ObtenerIncentivos(request, _context);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await LeerCuerpoAsync(response);
        Assert.Contains("idCompania", body);
    }

    [Fact]
    public async Task ObtenerIncentivos_ConIdCompaniaInvalido_DeberiaRetornarBadRequest()
    {
        var request = new FakeHttpRequestData(_context, "idCompania=abc");

        var response = await _fnIncentivo.ObtenerIncentivos(request, _context);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ObtenerIncentivos_ConIdCompaniaCero_DeberiaRetornarBadRequest()
    {
        var request = new FakeHttpRequestData(_context, "idCompania=0");

        var response = await _fnIncentivo.ObtenerIncentivos(request, _context);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ObtenerIncentivos_ConIdCompaniaValido_DeberiaRetornarOkYListaJson()
    {
        const int idCompania = 1;
        var request = new FakeHttpRequestData(_context, "idCompania=" + idCompania);
        var incentivos = new List<IncentivoInfo>
        {
            new() { Id = 10, IdCompania = idCompania, Codigo = "INC-001", IdTipoIncentivo = 1, Activo = true, FechaCreacion = DateTime.UtcNow }
        };
        _mockUseCase
            .Setup(u => u.EjecutarAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(incentivos);

        var response = await _fnIncentivo.ObtenerIncentivos(request, _context);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await LeerCuerpoAsync(response);
        Assert.Contains("INC-001", body);
        Assert.Contains("id", body);
    }

    [Fact]
    public async Task ObtenerIncentivos_CuandoUseCaseLanza_DeberiaRetornarInternalServerErrorYLoguear()
    {
        var request = new FakeHttpRequestData(_context, "idCompania=1");
        _mockUseCase
            .Setup(u => u.EjecutarAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de BD"));

        var response = await _fnIncentivo.ObtenerIncentivos(request, _context);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        _mockLogger.Verify(l => l.Error("Error al obtener incentivos", It.IsAny<Exception>()), Times.Once);
    }

    [Fact]
    public async Task ObtenerIncentivoPorId_ConIdInvalido_DeberiaRetornarBadRequest()
    {
        var request = new FakeHttpRequestData(_context);

        var response = await _fnIncentivo.ObtenerIncentivoPorId(request, "abc", _context);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ObtenerIncentivoPorId_ConIdInexistente_DeberiaRetornarNotFound()
    {
        var request = new FakeHttpRequestData(_context);
        _mockUseCase
            .Setup(u => u.ObtenerPorIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IncentivoInfo?)null);

        var response = await _fnIncentivo.ObtenerIncentivoPorId(request, "99", _context);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await LeerCuerpoAsync(response);
        Assert.Contains("99", body);
    }

    [Fact]
    public async Task ObtenerIncentivoPorId_ConIdValido_DeberiaRetornarOkYJson()
    {
        var request = new FakeHttpRequestData(_context);
        var incentivo = new IncentivoInfo
        {
            Id = 5,
            IdCompania = 1,
            Codigo = "INC-005",
            IdTipoIncentivo = 1,
            Activo = true,
            FechaCreacion = DateTime.UtcNow
        };
        _mockUseCase
            .Setup(u => u.ObtenerPorIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(incentivo);

        var response = await _fnIncentivo.ObtenerIncentivoPorId(request, "5", _context);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await LeerCuerpoAsync(response);
        Assert.Contains("INC-005", body);
    }

    [Fact]
    public async Task ObtenerIncentivoPorId_CuandoUseCaseLanza_DeberiaRetornarInternalServerErrorYLoguear()
    {
        var request = new FakeHttpRequestData(_context);
        _mockUseCase
            .Setup(u => u.ObtenerPorIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error"));

        var response = await _fnIncentivo.ObtenerIncentivoPorId(request, "5", _context);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        _mockLogger.Verify(l => l.Error(It.Is<string>(m => m.Contains("Error al obtener incentivo")), It.IsAny<Exception>()), Times.Once);
    }

    private static async Task<string> LeerCuerpoAsync(HttpResponseData response)
    {
        if (response.Body is MemoryStream ms)
        {
            ms.Position = 0;
            return Encoding.UTF8.GetString(ms.ToArray());
        }
        return string.Empty;
    }
}
