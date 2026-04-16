using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Digitalizacion.Api.PuntosFinales.BlobStorage.v1;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Puertos;

namespace SaludSa.Digitalizacion.Api.PruebasUnitarias.PuntosFinales.BlobStorage.v1;

/// <summary>
/// Pruebas unitarias para <see cref="EliminarBlobControlador"/>.
/// </summary>
public class EliminarBlobControladorPruebasUnitarias
{
    /// <summary>
    /// Rechaza caso de uso nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new EliminarBlobControlador(null!));
        Assert.Equal("eliminarBlob", ex.ParamName);
    }

    /// <summary>
    /// Eliminación correcta responde 204.
    /// </summary>
    [Fact]
    public async Task EliminarBlob_ConExito_DeberiaRetornarNoContent()
    {
        var mock = new Mock<IEliminarBlobCasoDeUso>(MockBehavior.Strict);
        mock.Setup(e => e.EjecutarAsync(
                It.Is<EliminarBlobDto>(d => d.Contenedor == "c" && d.NombreBlob == "b" && d.NombreConexion == null),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<bool>.Exito(true));

        var controlador = new EliminarBlobControlador(mock.Object);
        var resultado = await controlador.EliminarBlob("c", "b", null, CancellationToken.None);

        Assert.IsType<NoContentResult>(resultado);
    }

    /// <summary>
    /// Si el blob no existe, 404.
    /// </summary>
    [Fact]
    public async Task EliminarBlob_ConFallo_DeberiaRetornarNotFound()
    {
        var mock = new Mock<IEliminarBlobCasoDeUso>(MockBehavior.Strict);
        mock.Setup(e => e.EjecutarAsync(It.IsAny<EliminarBlobDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<bool>.Fallo("no existe"));

        var controlador = new EliminarBlobControlador(mock.Object);
        var resultado = await controlador.EliminarBlob("c", "b", null, CancellationToken.None);

        Assert.IsType<NotFoundObjectResult>(resultado);
    }
}
