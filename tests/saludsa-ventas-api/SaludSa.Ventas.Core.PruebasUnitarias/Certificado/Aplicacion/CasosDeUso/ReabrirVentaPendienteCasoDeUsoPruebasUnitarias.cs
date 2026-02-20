using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ReabrirVentaPendienteCasoDeUso.
/// </summary>
public class ReabrirVentaPendienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioVentasPendientes> _mockServicio;
    private readonly ReabrirVentaPendienteCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias
    /// </summary>
    public ReabrirVentaPendienteCasoDeUsoPruebasUnitarias()
    {
        _mockServicio = new Mock<IServicioVentasPendientes>();
        _casoDeUso = new ReabrirVentaPendienteCasoDeUso(_mockServicio.Object);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarVentaReabierta()
    {
        var ventaId = Guid.NewGuid();
        var usuarioId = 123;
        var request = new ReabrirVentaPendienteRequest
        {
            VentaId = ventaId,
            UsuarioId = usuarioId
        };

        _mockServicio
            .Setup(s => s.ReabrirAsync(ventaId, usuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(ventaId, resultado.Valor!.VentaId);
        Assert.True(resultado.Valor.Reabierta);
    }

    [Fact]
    public async Task EjecutarAsync_ConFalloEnServicio_DeberiaRetornarFallo()
    {
        var ventaId = Guid.NewGuid();
        var request = new ReabrirVentaPendienteRequest
        {
            VentaId = ventaId,
            UsuarioId = 123
        };

        _mockServicio
            .Setup(s => s.ReabrirAsync(ventaId, 123, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se pudo reabrir la venta", resultado.Error);
    }
}
