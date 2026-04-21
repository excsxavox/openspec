using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Catalogos.Api.PuntosFinales.CatalogoDetalle.v1;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Catalogos.Api.PruebasUnitarias.PuntosFinales.CatalogoDetalle.v1;

/// <summary>
/// Pruebas unitarias para <see cref="CatalogoDetalleControlador"/>.
/// </summary>
public class CatalogoDetalleControladorPruebasUnitarias
{
    /// <summary>
    /// Detalles por código de maestro exitosos devuelven Ok.
    /// </summary>
    [Fact]
    public async Task ObtenerPorCodigoMaestro_ConExito_DeberiaRetornarOk()
    {
        var lista = new List<CatalogoDetalleDto>
        {
            new() { Codigo = "A", Valor = "1" }
        };
        var mockPorCodigo = new Mock<IObtenerDetallesPorCodigoMaestroCasoDeUso>(MockBehavior.Strict);
        mockPorCodigo
            .Setup(o => o.EjecutarAsync(
                It.Is<ObtenerDetallesPorCodigoMaestroRequest>(r => r.Codigo == "COD"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<List<CatalogoDetalleDto>>.Exito(lista));

        var controlador = new CatalogoDetalleControlador(
            Mock.Of<ICrearCatalogoDetalleCasoDeUso>(),
            Mock.Of<IObtenerDetallesPorMaestroCasoDeUso>(),
            Mock.Of<IObtenerDetallesPorNivelCasoDeUso>(),
            mockPorCodigo.Object,
            new Mock<ILoggerPort>(MockBehavior.Loose).Object);

        var resultado = await controlador.ObtenerPorCodigoMaestro("COD", null, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var envoltorio = Assert.IsType<RespuestaApi<List<CatalogoDetalleDto>>>(ok.Value);
        Assert.Single(envoltorio.Data!);
    }
}
