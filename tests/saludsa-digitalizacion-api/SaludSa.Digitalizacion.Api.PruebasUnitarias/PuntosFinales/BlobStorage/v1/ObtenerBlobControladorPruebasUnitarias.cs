using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Digitalizacion.Api.PuntosFinales.BlobStorage.v1;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Puertos;

namespace SaludSa.Digitalizacion.Api.PruebasUnitarias.PuntosFinales.BlobStorage.v1;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerBlobControlador"/>.
/// </summary>
public class ObtenerBlobControladorPruebasUnitarias
{
    /// <summary>
    /// Rechaza caso de uso nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new ObtenerBlobControlador(null!));
        Assert.Equal("obtenerBlob", ex.ParamName);
    }

    /// <summary>
    /// Blob encontrado devuelve 200 con DTO.
    /// </summary>
    [Fact]
    public async Task ObtenerBlob_ConExito_DeberiaRetornarOk()
    {
        var obtenido = new ObtenerBlobDto
        {
            Contenedor = "c",
            NombreBlob = "f.txt",
            Contenido = [10],
            Informacion = new BlobDto { TipoContenido = "text/plain" }
        };
        var mock = new Mock<IObtenerBlobCasoDeUso>(MockBehavior.Strict);
        mock.Setup(o => o.EjecutarAsync("c", "f.txt", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<ObtenerBlobDto>.Exito(obtenido));

        var controlador = new ObtenerBlobControlador(mock.Object);
        var resultado = await controlador.ObtenerBlob("c", "f.txt", null, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.Same(obtenido, ok.Value);
    }

    /// <summary>
    /// Blob inexistente devuelve 404.
    /// </summary>
    [Fact]
    public async Task ObtenerBlob_ConFallo_DeberiaRetornarNotFound()
    {
        var mock = new Mock<IObtenerBlobCasoDeUso>(MockBehavior.Strict);
        mock.Setup(o => o.EjecutarAsync("c", "x", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<ObtenerBlobDto>.Fallo("no"));

        var controlador = new ObtenerBlobControlador(mock.Object);
        var resultado = await controlador.ObtenerBlob("c", "x", null, CancellationToken.None);

        Assert.IsType<NotFoundObjectResult>(resultado);
    }

    /// <summary>
    /// Descarga expone archivo con tipo MIME del blob.
    /// </summary>
    [Fact]
    public async Task DescargarBlob_ConExito_DeberiaRetornarFile()
    {
        var obtenido = new ObtenerBlobDto
        {
            Contenedor = "c",
            NombreBlob = "a.bin",
            Contenido = [1, 2, 3],
            Informacion = new BlobDto { TipoContenido = "application/octet-stream" }
        };
        var mock = new Mock<IObtenerBlobCasoDeUso>(MockBehavior.Strict);
        mock.Setup(o => o.EjecutarAsync("c", "a.bin", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<ObtenerBlobDto>.Exito(obtenido));

        var controlador = new ObtenerBlobControlador(mock.Object);
        var resultado = await controlador.DescargarBlob("c", "a.bin", null, CancellationToken.None);

        var file = Assert.IsType<FileContentResult>(resultado);
        Assert.Equal("application/octet-stream", file.ContentType);
        Assert.Equal("a.bin", file.FileDownloadName);
        Assert.Equal(obtenido.Contenido, file.FileContents);
    }
}
