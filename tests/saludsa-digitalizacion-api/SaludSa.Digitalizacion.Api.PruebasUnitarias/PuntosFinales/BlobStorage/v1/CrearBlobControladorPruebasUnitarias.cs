using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Digitalizacion.Api.PuntosFinales.BlobStorage.v1;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Puertos;

namespace SaludSa.Digitalizacion.Api.PruebasUnitarias.PuntosFinales.BlobStorage.v1;

/// <summary>
/// Pruebas unitarias para <see cref="CrearBlobControlador"/>.
/// </summary>
public class CrearBlobControladorPruebasUnitarias
{
    /// <summary>
    /// Rechaza caso de uso nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new CrearBlobControlador(null!));
        Assert.Equal("crearBlob", ex.ParamName);
    }

    /// <summary>
    /// Fallo del caso de uso se expone como 400.
    /// </summary>
    [Fact]
    public async Task CrearBlob_ConResultadoFallido_DeberiaRetornarBadRequest()
    {
        var dto = new CrearBlobDto
        {
            Contenedor = "c",
            NombreBlob = "a.pdf",
            Contenido = [1]
        };
        var mock = new Mock<ICrearBlobCasoDeUso>(MockBehavior.Strict);
        mock.Setup(c => c.EjecutarAsync(dto, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<BlobDto>.Fallo("error"));

        var controlador = new CrearBlobControlador(mock.Object);
        var resultado = await controlador.CrearBlob(dto, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    /// <summary>
    /// Éxito devuelve 201 con ubicación generada vía <see cref="IUrlHelper"/>.
    /// </summary>
    [Fact]
    public async Task CrearBlob_ConExito_DeberiaRetornarCreated()
    {
        var dto = new CrearBlobDto
        {
            Contenedor = "cont",
            NombreBlob = "doc.pdf",
            Contenido = [1, 2],
            NombreConexion = "kv-conn"
        };
        var blob = new BlobDto { Contenedor = "cont", NombreBlob = "doc.pdf", Uri = "https://x/blob" };
        var mock = new Mock<ICrearBlobCasoDeUso>(MockBehavior.Strict);
        mock.Setup(c => c.EjecutarAsync(dto, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<BlobDto>.Exito(blob));

        var mockUrl = new Mock<IUrlHelper>(MockBehavior.Loose);
        mockUrl.Setup(u => u.Action(It.IsAny<UrlActionContext>())).Returns("https://api/v1/ObtenerBlob/cont/doc.pdf");

        var controlador = new CrearBlobControlador(mock.Object) { Url = mockUrl.Object };
        var resultado = await controlador.CrearBlob(dto, CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(resultado);
        Assert.Equal(nameof(ObtenerBlobControlador.ObtenerBlob), created.ActionName);
        Assert.Equal("ObtenerBlob", created.ControllerName);
        Assert.Same(blob, created.Value);
    }
}
