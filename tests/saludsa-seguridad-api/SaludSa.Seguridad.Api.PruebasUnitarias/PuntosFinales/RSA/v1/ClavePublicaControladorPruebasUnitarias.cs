using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Infraestructura.Servicios;
using SaludSa.Seguridad.Api.PuntosFinales.RSA.v1;

namespace SaludSa.Seguridad.Api.PruebasUnitarias.PuntosFinales.RSA.v1;

/// <summary>
/// Pruebas unitarias para <see cref="ClavePublicaControlador"/>.
/// </summary>
public class ClavePublicaControladorPruebasUnitarias
{
    private readonly Mock<IServicioCifradoRsa> _mockServicio = new();

    /// <summary>
    /// Rechaza servicio de cifrado nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConServicioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ClavePublicaControlador(null!, NullLogger<ClavePublicaControlador>.Instance));
        Assert.Equal("servicioCifradoRSA", ex.ParamName);
    }

    /// <summary>
    /// Rechaza logger nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ClavePublicaControlador(_mockServicio.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    /// <summary>
    /// Respuesta 200 con cuerpo estándar y datos de clave pública.
    /// </summary>
    [Fact]
    public async Task ObtenerClavePublica_ConServicioCorrecto_DeberiaRetornarOkConDatos()
    {
        const string pem = "-----BEGIN PUBLIC KEY-----\nMIIB...\n-----END PUBLIC KEY-----";
        _mockServicio.Setup(s => s.ObtenerClavePublicaAsync()).ReturnsAsync(pem);

        var controlador = new ClavePublicaControlador(
            _mockServicio.Object,
            NullLogger<ClavePublicaControlador>.Instance);

        var resultado = await controlador.ObtenerClavePublica();

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var envoltorio = Assert.IsType<RespuestaApi<ClavePublicaResponse>>(ok.Value);
        Assert.NotNull(envoltorio.Data);
        Assert.Equal(pem, envoltorio.Data!.ClavePublica);
        Assert.Equal("PEM", envoltorio.Data.Formato);
        Assert.Equal("RSA", envoltorio.Data.Algoritmo);
        Assert.Equal(2048, envoltorio.Data.TamanoClave);
        Assert.Equal(200, envoltorio.Resultado.Codigo);
    }

    /// <summary>
    /// Si el servicio falla, se devuelve error interno estandarizado.
    /// </summary>
    [Fact]
    public async Task ObtenerClavePublica_ConExcepcionDelServicio_DeberiaRetornarError500()
    {
        _mockServicio
            .Setup(s => s.ObtenerClavePublicaAsync())
            .ThrowsAsync(new InvalidOperationException("vault"));

        var controlador = new ClavePublicaControlador(
            _mockServicio.Object,
            NullLogger<ClavePublicaControlador>.Instance);

        var resultado = await controlador.ObtenerClavePublica();

        var error = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(StatusCodes.Status500InternalServerError, error.StatusCode);
        var envoltorio = Assert.IsType<RespuestaApi>(error.Value);
        Assert.Equal(500, envoltorio.Resultado.Codigo);
    }
}
