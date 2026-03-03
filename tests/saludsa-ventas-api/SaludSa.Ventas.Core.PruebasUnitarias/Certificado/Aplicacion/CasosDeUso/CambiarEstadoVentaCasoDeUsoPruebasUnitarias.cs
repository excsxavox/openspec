using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para CambiarEstadoVentaCasoDeUso.
/// </summary>
public class CambiarEstadoVentaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioVenta> _mockServicioVenta;
    private readonly Mock<ILogger<CambiarEstadoVentaCasoDeUso>> _mockLogger;
    private readonly CambiarEstadoVentaCasoDeUso _casoDeUso;

    public CambiarEstadoVentaCasoDeUsoPruebasUnitarias()
    {
        _mockServicioVenta = new Mock<IServicioVenta>();
        _mockLogger = new Mock<ILogger<CambiarEstadoVentaCasoDeUso>>();
        _casoDeUso = new CambiarEstadoVentaCasoDeUso(
            _mockServicioVenta.Object,
            _mockLogger.Object);
    }

    [Fact]
    public async Task EjecutarAsync_TransicionValida_DeberiaRetornarExito()
    {
        var ventaId = Guid.NewGuid();
        var request = new CambiarEstadoVentaRequest
        {
            VentaId = ventaId,
            NuevoEstado = "ACEPTADA",
            UsuarioId = 1
        };

        _mockServicioVenta
            .Setup(s => s.ObtenerEstadoActualAsync(ventaId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VentaEstadoActual { EstadoActual = "PENDIENTE" });

        _mockServicioVenta
            .Setup(s => s.ActualizarEstadoAsync(
                ventaId, "ACEPTADA", It.IsAny<int>(),
                It.IsAny<string?>(), It.IsAny<long?>(),
                It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Equal("PENDIENTE", resultado.Valor!.EstadoAnterior);
        Assert.Equal("ACEPTADA", resultado.Valor.EstadoActual);
    }

    [Fact]
    public async Task EjecutarAsync_VentaNoExiste_DeberiaRetornarFallo()
    {
        var ventaId = Guid.NewGuid();
        var request = new CambiarEstadoVentaRequest
        {
            VentaId = ventaId,
            NuevoEstado = "ACEPTADA",
            UsuarioId = 1
        };

        _mockServicioVenta
            .Setup(s => s.ObtenerEstadoActualAsync(ventaId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((VentaEstadoActual?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("no existe", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_TransicionInvalida_DeberiaRetornarFallo()
    {
        var ventaId = Guid.NewGuid();
        var request = new CambiarEstadoVentaRequest
        {
            VentaId = ventaId,
            NuevoEstado = "PENDIENTE",
            UsuarioId = 1
        };

        _mockServicioVenta
            .Setup(s => s.ObtenerEstadoActualAsync(ventaId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VentaEstadoActual { EstadoActual = "COMPLETADO" });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("No es válido", resultado.Error);
    }

    [Theory]
    [InlineData("PENDIENTE", "ACEPTADA", true)]
    [InlineData("PENDIENTE", "RECHAZADA", true)]
    [InlineData("PENDIENTE", "COMPLETADO", true)]
    [InlineData("ACEPTADA", "COMPLETADO", true)]
    [InlineData("COMPLETADO", "PENDIENTE", false)]
    [InlineData("RECHAZADA", "ACEPTADA", false)]
    [InlineData("CANCELADA", "PENDIENTE", false)]
    public async Task EjecutarAsync_ReglasDeTransicion_DeberiaValidarCorrectamente(
        string estadoActual, string nuevoEstado, bool deberiaSerExitoso)
    {
        var ventaId = Guid.NewGuid();
        var request = new CambiarEstadoVentaRequest
        {
            VentaId = ventaId,
            NuevoEstado = nuevoEstado,
            UsuarioId = 1
        };

        _mockServicioVenta
            .Setup(s => s.ObtenerEstadoActualAsync(ventaId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VentaEstadoActual { EstadoActual = estadoActual });

        if (deberiaSerExitoso)
        {
            _mockServicioVenta
                .Setup(s => s.ActualizarEstadoAsync(
                    ventaId, nuevoEstado, It.IsAny<int>(),
                    It.IsAny<string?>(), It.IsAny<long?>(),
                    It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
        }

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Equal(deberiaSerExitoso, resultado.EsExitoso);
    }

    [Fact]
    public async Task EjecutarAsync_ActualizarEstadoFalla_DeberiaRetornarFallo()
    {
        var ventaId = Guid.NewGuid();
        var request = new CambiarEstadoVentaRequest
        {
            VentaId = ventaId,
            NuevoEstado = "ACEPTADA",
            UsuarioId = 1
        };

        _mockServicioVenta
            .Setup(s => s.ObtenerEstadoActualAsync(ventaId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VentaEstadoActual { EstadoActual = "PENDIENTE" });

        _mockServicioVenta
            .Setup(s => s.ActualizarEstadoAsync(
                ventaId, "ACEPTADA", It.IsAny<int>(),
                It.IsAny<string?>(), It.IsAny<long?>(),
                It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se pudo actualizar", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarFallo()
    {
        var ventaId = Guid.NewGuid();
        var request = new CambiarEstadoVentaRequest
        {
            VentaId = ventaId,
            NuevoEstado = "ACEPTADA",
            UsuarioId = 1
        };

        _mockServicioVenta
            .Setup(s => s.ObtenerEstadoActualAsync(ventaId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error de servicio"));

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al cambiar estado", resultado.Error);
    }
}
