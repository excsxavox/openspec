using Moq;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1;

namespace SaludSa.Usuarios.Api.PruebasUnitarias.PuntosFinales.Usuario.v1;

/// <summary>
/// Pruebas unitarias para LugarUsuarioControlador.
/// </summary>
public class LugarUsuarioControladorPruebasUnitarias
{
    private readonly Mock<IObtenerLugarPorIdCasoDeUso> _mockObtenerLugarPorId;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly LugarUsuarioControlador _controlador;

    public LugarUsuarioControladorPruebasUnitarias()
    {
        _mockObtenerLugarPorId = new Mock<IObtenerLugarPorIdCasoDeUso>();
        _mockLogger = new Mock<ILoggerPort>();
        _controlador = new LugarUsuarioControlador(_mockObtenerLugarPorId.Object, _mockLogger.Object);
    }

    [Fact]
    public async Task ObtenerLugarPorId_Exitoso_DeberiaRetornarOk()
    {
        var idLugar = Guid.NewGuid();
        var respuesta = new LugarDetalleDto(
            IdLugar: idLugar,
            IdCompania: Guid.NewGuid(),
            IdZona: Guid.NewGuid(),
            IdLugarPadre: null,
            CodigoLugar: "COD",
            NombreLugar: "Lugar",
            Activo: true,
            IdAffinity: null);
        _mockObtenerLugarPorId
            .Setup(c => c.EjecutarAsync(idLugar, It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerLugarPorId(idLugar, default);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuestaApi = Assert.IsType<SaludSa.Compartido.Aplicacion.Contratos.RespuestaApi<LugarDetalleDto>>(okResult.Value);
        Assert.Equal(200, respuestaApi.Resultado.Codigo);
    }

    [Fact]
    public async Task ObtenerLugarPorId_LugarNoEncontrado_DeberiaRetornarNotFound()
    {
        var idLugar = Guid.NewGuid();
        _mockObtenerLugarPorId
            .Setup(c => c.EjecutarAsync(idLugar, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new EntidadNoEncontradaException("Lugar", idLugar));

        var resultado = await _controlador.ObtenerLugarPorId(idLugar, default);

        var notFound = Assert.IsType<NotFoundObjectResult>(resultado);
        Assert.NotNull(notFound.Value);
    }
}
