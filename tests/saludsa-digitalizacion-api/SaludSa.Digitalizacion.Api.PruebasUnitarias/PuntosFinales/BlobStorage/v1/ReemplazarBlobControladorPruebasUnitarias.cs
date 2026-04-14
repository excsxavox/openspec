using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Digitalizacion.Api.PuntosFinales.BlobStorage.v1;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Puertos;

namespace SaludSa.Digitalizacion.Api.PruebasUnitarias.PuntosFinales.BlobStorage.v1;

/// <summary>
/// Pruebas unitarias para <see cref="ReemplazarBlobControlador"/>.
/// </summary>
public class ReemplazarBlobControladorPruebasUnitarias
{
    /// <summary>
    /// Rechaza caso de uso nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new ReemplazarBlobControlador(null!));
        Assert.Equal("reemplazarBlob", ex.ParamName);
    }

    /// <summary>
    /// Reemplazo exitoso devuelve el blob actualizado.
    /// </summary>
    [Fact]
    public async Task ReemplazarBlob_ConExito_DeberiaRetornarOk()
    {
        var dto = new ReemplazarBlobDto { Contenido = [9] };
        var blob = new BlobDto { Contenedor = "c", NombreBlob = "f.pdf" };
        var mock = new Mock<IReemplazarBlobCasoDeUso>(MockBehavior.Strict);
        mock.Setup(r => r.EjecutarAsync(
                It.Is<ReemplazarBlobDto>(d => d.Contenedor == "c" && d.NombreBlob == "f.pdf" && d.Contenido.SequenceEqual(dto.Contenido)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<BlobDto>.Exito(blob));

        var controlador = new ReemplazarBlobControlador(mock.Object);
        var resultado = await controlador.ReemplazarBlob("c", "f.pdf", dto, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.Same(blob, ok.Value);
    }

    /// <summary>
    /// Mensaje con "no existe" se mapea a 404.
    /// </summary>
    [Fact]
    public async Task ReemplazarBlob_ConBlobInexistente_DeberiaRetornarNotFound()
    {
        var dto = new ReemplazarBlobDto();
        var mock = new Mock<IReemplazarBlobCasoDeUso>(MockBehavior.Strict);
        mock.Setup(r => r.EjecutarAsync(It.IsAny<ReemplazarBlobDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<BlobDto>.Fallo("El blob no existe en el contenedor"));

        var controlador = new ReemplazarBlobControlador(mock.Object);
        var resultado = await controlador.ReemplazarBlob("c", "x", dto, CancellationToken.None);

        Assert.IsType<NotFoundObjectResult>(resultado);
    }

    /// <summary>
    /// Otros errores del caso de uso son 400.
    /// </summary>
    [Fact]
    public async Task ReemplazarBlob_ConOtroError_DeberiaRetornarBadRequest()
    {
        var dto = new ReemplazarBlobDto();
        var mock = new Mock<IReemplazarBlobCasoDeUso>(MockBehavior.Strict);
        mock.Setup(r => r.EjecutarAsync(It.IsAny<ReemplazarBlobDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<BlobDto>.Fallo("validación"));

        var controlador = new ReemplazarBlobControlador(mock.Object);
        var resultado = await controlador.ReemplazarBlob("c", "x", dto, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }
}
