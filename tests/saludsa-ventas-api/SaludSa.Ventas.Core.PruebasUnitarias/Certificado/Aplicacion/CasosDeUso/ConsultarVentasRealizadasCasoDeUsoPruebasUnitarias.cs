using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarVentasRealizadasCasoDeUso.
/// </summary>
public class ConsultarVentasRealizadasCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioVentasRealizadas> _mockServicio;
    private readonly ConsultarVentasRealizadasCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias
    /// </summary>
    public ConsultarVentasRealizadasCasoDeUsoPruebasUnitarias()
    {
        _mockServicio = new Mock<IServicioVentasRealizadas>();
        _casoDeUso = new ConsultarVentasRealizadasCasoDeUso(_mockServicio.Object);
    }

    [Fact]
    public async Task EjecutarAsync_ConVentasRealizadas_DeberiaRetornarLista()
    {
        var usuarioId = 123;
        var request = new ConsultarVentasRealizadasRequest { UsuarioId = usuarioId };

        var ventasRealizadas = new List<VentaRealizada>
        {
            new VentaRealizada
            {
                VentaId = Guid.NewGuid(),
                UsuarioId = usuarioId,
                Estado = "REALIZADA",
                FechaRealizacion = DateTime.UtcNow,
                Monto = 1500.50m
            },
            new VentaRealizada
            {
                VentaId = Guid.NewGuid(),
                UsuarioId = usuarioId,
                Estado = "REALIZADA",
                FechaRealizacion = DateTime.UtcNow.AddDays(-1),
                Monto = 2300.00m
            }
        };

        _mockServicio
            .Setup(s => s.ObtenerAsync(usuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventasRealizadas);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(2, resultado.Valor!.Ventas.Count);
    }

    [Fact]
    public async Task EjecutarAsync_SinVentasRealizadas_DeberiaRetornarListaVacia()
    {
        var request = new ConsultarVentasRealizadasRequest { UsuarioId = 999 };

        _mockServicio
            .Setup(s => s.ObtenerAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VentaRealizada>());

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(0, resultado.Valor!.Ventas.Count);
    }

    [Fact]
    public async Task EjecutarAsync_DeberiaMapearCorrectamenteLosDto()
    {
        var ventaId = Guid.NewGuid();
        var fechaRealizacion = DateTime.UtcNow;
        var monto = 5000.75m;
        var request = new ConsultarVentasRealizadasRequest { UsuarioId = 100 };

        var ventasRealizadas = new List<VentaRealizada>
        {
            new VentaRealizada
            {
                VentaId = ventaId,
                UsuarioId = 100,
                Estado = "REALIZADA",
                FechaRealizacion = fechaRealizacion,
                Monto = monto
            }
        };

        _mockServicio
            .Setup(s => s.ObtenerAsync(100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventasRealizadas);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        var ventaDto = resultado.Valor!.Ventas[0];
        Assert.Equal(ventaId, ventaDto.VentaId);
        Assert.Equal("REALIZADA", ventaDto.Estado);
        Assert.Equal(fechaRealizacion, ventaDto.FechaRealizacion);
        Assert.Equal(monto, ventaDto.Monto);
    }
}
