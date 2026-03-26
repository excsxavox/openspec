using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Shared.Aplicacion.UnidadTrabajo;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarDireccionesBienesActivasCasoDeUso.
/// </summary>
public class ConsultarDireccionesBienesActivasCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentasUnidadTrabajo> _mockUnidadTrabajo;
    private readonly ConsultarDireccionesBienesActivasCasoDeUso _casoDeUso;

    public ConsultarDireccionesBienesActivasCasoDeUsoPruebasUnitarias()
    {
        _mockUnidadTrabajo = new Mock<IVentasUnidadTrabajo>();
        _casoDeUso = new ConsultarDireccionesBienesActivasCasoDeUso(_mockUnidadTrabajo.Object);
    }

    [Fact]
    public void Constructor_ConUnidadTrabajoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDireccionesBienesActivasCasoDeUso(null!));
        Assert.Equal("unidadTrabajo", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConNumeroIdentificacionVacio_DeberiaRetornarFallo()
    {
        var request = new ConsultarDireccionesBienesActivasRequest
        {
            NumeroIdentificacion = "",
            IdCompania = Guid.NewGuid()
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.EsExitoso);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaVacio_DeberiaRetornarFallo()
    {
        var request = new ConsultarDireccionesBienesActivasRequest
        {
            NumeroIdentificacion = "1234567890",
            IdCompania = Guid.Empty
        };

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.EsExitoso);
    }
}
