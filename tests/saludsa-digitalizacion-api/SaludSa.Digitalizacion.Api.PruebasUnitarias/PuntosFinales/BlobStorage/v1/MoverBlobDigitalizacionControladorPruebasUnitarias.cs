using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Digitalizacion.Api.PuntosFinales.BlobStorage.v1;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Puertos;

namespace SaludSa.Digitalizacion.Api.PruebasUnitarias.PuntosFinales.BlobStorage.v1;

/// <summary>
/// Pruebas unitarias para <see cref="MoverBlobDigitalizacionControlador"/>.
/// </summary>
public class MoverBlobDigitalizacionControladorPruebasUnitarias
{
    /// <summary>
    /// Rechaza caso de uso nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new MoverBlobDigitalizacionControlador(null!));
        Assert.Equal("moverBlobDigitalizacion", ex.ParamName);
    }

    /// <summary>
    /// Éxito devuelve 200 con cuerpo del resultado.
    /// </summary>
    [Fact]
    public async Task MoverBlobDigitalizacion_ConExito_DeberiaRetornarOk()
    {
        var dto = new MoverBlobDigitalizacionDto { NombreCarpetaRaiz = "s", CarpetaOrigen = "A", CarpetaDestino = "B", RutaRelativaBlob = "x" };
        var valor = new MoverBlobDigitalizacionResultadoDto { UriDestino = "u" };
        var mock = new Mock<IMoverBlobDigitalizacionCasoDeUso>(MockBehavior.Strict);
        mock.Setup(m => m.EjecutarAsync(dto, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ResultadoMoverBlobDigitalizacion.Exito(valor, "ok"));

        var controlador = new MoverBlobDigitalizacionControlador(mock.Object);
        var resultado = await controlador.MoverBlobDigitalizacion(dto, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.Same(valor, ok.Value);
    }

    /// <summary>
    /// Validación fallida → 400.
    /// </summary>
    [Fact]
    public async Task MoverBlobDigitalizacion_Validacion_DeberiaRetornarBadRequest()
    {
        var dto = new MoverBlobDigitalizacionDto();
        var mock = new Mock<IMoverBlobDigitalizacionCasoDeUso>(MockBehavior.Strict);
        mock.Setup(m => m.EjecutarAsync(dto, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ResultadoMoverBlobDigitalizacion.Fallo("inválido", MoverBlobDigitalizacionFalloCategoria.Validacion));

        var controlador = new MoverBlobDigitalizacionControlador(mock.Object);
        var resultado = await controlador.MoverBlobDigitalizacion(dto, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    /// <summary>
    /// Origen inexistente → 404.
    /// </summary>
    [Fact]
    public async Task MoverBlobDigitalizacion_OrigenNoExiste_DeberiaRetornarNotFound()
    {
        var dto = new MoverBlobDigitalizacionDto();
        var mock = new Mock<IMoverBlobDigitalizacionCasoDeUso>(MockBehavior.Strict);
        mock.Setup(m => m.EjecutarAsync(dto, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ResultadoMoverBlobDigitalizacion.Fallo("no hay", MoverBlobDigitalizacionFalloCategoria.OrigenNoExiste));

        var controlador = new MoverBlobDigitalizacionControlador(mock.Object);
        var resultado = await controlador.MoverBlobDigitalizacion(dto, CancellationToken.None);

        Assert.IsType<NotFoundObjectResult>(resultado);
    }

    /// <summary>
    /// Destino ya ocupado → 409.
    /// </summary>
    [Fact]
    public async Task MoverBlobDigitalizacion_DestinoExiste_DeberiaRetornarConflict()
    {
        var dto = new MoverBlobDigitalizacionDto();
        var mock = new Mock<IMoverBlobDigitalizacionCasoDeUso>(MockBehavior.Strict);
        mock.Setup(m => m.EjecutarAsync(dto, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ResultadoMoverBlobDigitalizacion.Fallo("dup", MoverBlobDigitalizacionFalloCategoria.DestinoExiste));

        var controlador = new MoverBlobDigitalizacionControlador(mock.Object);
        var resultado = await controlador.MoverBlobDigitalizacion(dto, CancellationToken.None);

        Assert.IsType<ConflictObjectResult>(resultado);
    }

    /// <summary>
    /// Error interno → 500.
    /// </summary>
    [Fact]
    public async Task MoverBlobDigitalizacion_ErrorInterno_DeberiaRetornar500()
    {
        var dto = new MoverBlobDigitalizacionDto();
        var mock = new Mock<IMoverBlobDigitalizacionCasoDeUso>(MockBehavior.Strict);
        mock.Setup(m => m.EjecutarAsync(dto, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ResultadoMoverBlobDigitalizacion.Fallo("fallo", MoverBlobDigitalizacionFalloCategoria.ErrorInterno));

        var controlador = new MoverBlobDigitalizacionControlador(mock.Object);
        var resultado = await controlador.MoverBlobDigitalizacion(dto, CancellationToken.None);

        var obj = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(StatusCodes.Status500InternalServerError, obj.StatusCode);
    }
}
