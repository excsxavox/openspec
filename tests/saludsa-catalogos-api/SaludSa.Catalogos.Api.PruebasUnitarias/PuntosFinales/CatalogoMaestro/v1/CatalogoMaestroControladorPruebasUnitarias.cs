using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Catalogos.Api.PuntosFinales.CatalogoMaestro.v1;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Catalogos.Api.PruebasUnitarias.PuntosFinales.CatalogoMaestro.v1;

/// <summary>
/// Pruebas unitarias para <see cref="CatalogoMaestroControlador"/>.
/// </summary>
public class CatalogoMaestroControladorPruebasUnitarias
{
    /// <summary>
    /// Obtener por id exitoso devuelve Ok con DTO.
    /// </summary>
    [Fact]
    public async Task ObtenerPorId_ConResultadoExitoso_DeberiaRetornarOk()
    {
        var id = Guid.NewGuid();
        var dto = new CatalogoDto { IdCatalogos = id, Codigo = "C1", Valor = "V1" };
        var mockObtener = new Mock<IObtenerCatalogoCasoDeUso>(MockBehavior.Strict);
        mockObtener
            .Setup(o => o.EjecutarAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<CatalogoDto>.Exito(dto));

        var controlador = new CatalogoMaestroControlador(
            mockObtener.Object,
            Mock.Of<IObtenerTodosCatalogosCasoDeUso>(),
            Mock.Of<ICrearCatalogoCasoDeUso>(),
            Mock.Of<IActualizarCatalogoCasoDeUso>(),
            Mock.Of<IEliminarCatalogoCasoDeUso>(),
            Mock.Of<IObtenerCatalogoDetallesCasoDeUso>(),
            new Mock<ILoggerPort>(MockBehavior.Loose).Object);

        var resultado = await controlador.ObtenerPorId(id, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var envoltorio = Assert.IsType<RespuestaApi<CatalogoDto>>(ok.Value);
        Assert.Equal(id, envoltorio.Data!.IdCatalogos);
    }

    /// <summary>
    /// Código vacío en maestro-detalles debe responder bad request sin invocar el caso de uso.
    /// </summary>
    [Fact]
    public async Task ObtenerCatalogoDetalles_ConCodigoVacio_DeberiaRetornarBadRequest()
    {
        var mockDetalles = new Mock<IObtenerCatalogoDetallesCasoDeUso>(MockBehavior.Strict);

        var controlador = new CatalogoMaestroControlador(
            Mock.Of<IObtenerCatalogoCasoDeUso>(),
            Mock.Of<IObtenerTodosCatalogosCasoDeUso>(),
            Mock.Of<ICrearCatalogoCasoDeUso>(),
            Mock.Of<IActualizarCatalogoCasoDeUso>(),
            Mock.Of<IEliminarCatalogoCasoDeUso>(),
            mockDetalles.Object,
            new Mock<ILoggerPort>(MockBehavior.Loose).Object);

        var resultado = await controlador.ObtenerCatalogoDetalles("   ", null, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
        mockDetalles.Verify(
            d => d.EjecutarAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
