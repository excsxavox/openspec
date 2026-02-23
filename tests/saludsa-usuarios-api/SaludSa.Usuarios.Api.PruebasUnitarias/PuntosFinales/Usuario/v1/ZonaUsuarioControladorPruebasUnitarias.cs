using Moq;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1;

namespace SaludSa.Usuarios.Api.PruebasUnitarias.PuntosFinales.Usuario.v1;

/// <summary>
/// Pruebas unitarias para ZonaUsuarioControlador.
/// </summary>
public class ZonaUsuarioControladorPruebasUnitarias
{
    private readonly Mock<IObtenerZonaPorIdCasoDeUso> _mockObtenerZonaPorId;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ZonaUsuarioControlador _controlador;

    public ZonaUsuarioControladorPruebasUnitarias()
    {
        _mockObtenerZonaPorId = new Mock<IObtenerZonaPorIdCasoDeUso>();
        _mockLogger = new Mock<ILoggerPort>();
        _controlador = new ZonaUsuarioControlador(_mockObtenerZonaPorId.Object, _mockLogger.Object);
    }

    [Fact]
    public async Task ObtenerZonaPorId_Exitoso_DeberiaRetornarOk()
    {
        var idZona = Guid.NewGuid();
        var respuesta = new ZonaDetalleDto(
            IdZona: idZona,
            IdCompania: Guid.NewGuid(),
            IdZonaPadre: null,
            TipoZona: "Tipo",
            NombreZona: "Zona",
            RutaZona: "Ruta",
            Nivel: 1,
            Activo: true);
        _mockObtenerZonaPorId
            .Setup(c => c.EjecutarAsync(idZona, It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerZonaPorId(idZona, default);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuestaApi = Assert.IsType<SaludSa.Compartido.Aplicacion.Contratos.RespuestaApi<ZonaDetalleDto>>(okResult.Value);
        Assert.Equal(200, respuestaApi.Resultado.Codigo);
    }

    [Fact]
    public async Task ObtenerZonaPorId_ZonaNoEncontrada_DeberiaRetornarNotFound()
    {
        var idZona = Guid.NewGuid();
        _mockObtenerZonaPorId
            .Setup(c => c.EjecutarAsync(idZona, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new EntidadNoEncontradaException("Zona", idZona));

        var resultado = await _controlador.ObtenerZonaPorId(idZona, default);

        var notFound = Assert.IsType<NotFoundObjectResult>(resultado);
        Assert.NotNull(notFound.Value);
    }
}
