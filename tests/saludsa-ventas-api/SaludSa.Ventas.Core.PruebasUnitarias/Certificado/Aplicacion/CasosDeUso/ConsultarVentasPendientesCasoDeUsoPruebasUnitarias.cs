using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarVentasPendientesCasoDeUso.
/// </summary>
public class ConsultarVentasPendientesCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioVentasPendientes> _mockServicio;
    private readonly ConsultarVentasPendientesCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias
    /// </summary>
    public ConsultarVentasPendientesCasoDeUsoPruebasUnitarias()
    {
        _mockServicio = new Mock<IServicioVentasPendientes>();
        _casoDeUso = new ConsultarVentasPendientesCasoDeUso(_mockServicio.Object);
    }

    [Fact]
    public async Task EjecutarAsync_ConVentasPendientes_DeberiaRetornarLista()
    {
        var usuarioId = 123;
        var request = new ConsultarVentasPendientesRequest { UsuarioId = usuarioId };

        var ventasPendientes = new List<VentaPendiente>
        {
            new VentaPendiente
            {
                VentaId = Guid.NewGuid(),
                UsuarioId = usuarioId,
                Estado = "PENDIENTE",
                FechaCreacion = DateTime.UtcNow
            },
            new VentaPendiente
            {
                VentaId = Guid.NewGuid(),
                UsuarioId = usuarioId,
                Estado = "PENDIENTE",
                FechaCreacion = DateTime.UtcNow.AddDays(-1)
            }
        };

        _mockServicio
            .Setup(s => s.ObtenerPendientesAsync(usuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventasPendientes);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(2, resultado.Valor!.Ventas.Count);
    }

    [Fact]
    public async Task EjecutarAsync_SinVentasPendientes_DeberiaRetornarListaVacia()
    {
        var request = new ConsultarVentasPendientesRequest { UsuarioId = 999 };

        _mockServicio
            .Setup(s => s.ObtenerPendientesAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VentaPendiente>());

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(0, resultado.Valor!.Ventas.Count);
    }

    [Fact]
    public async Task EjecutarAsync_DeberiaMapearCorrectamenteLosDto()
    {
        var ventaId = Guid.NewGuid();
        var fechaCreacion = DateTime.UtcNow;
        var request = new ConsultarVentasPendientesRequest { UsuarioId = 100 };

        var ventasPendientes = new List<VentaPendiente>
        {
            new VentaPendiente
            {
                VentaId = ventaId,
                UsuarioId = 100,
                Estado = "PENDIENTE",
                FechaCreacion = fechaCreacion
            }
        };

        _mockServicio
            .Setup(s => s.ObtenerPendientesAsync(100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventasPendientes);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        var ventaDto = resultado.Valor!.Ventas[0];
        Assert.Equal(ventaId, ventaDto.VentaId);
        Assert.Equal("PENDIENTE", ventaDto.Estado);
        Assert.Equal(fechaCreacion, ventaDto.FechaCreacion);
    }
}
