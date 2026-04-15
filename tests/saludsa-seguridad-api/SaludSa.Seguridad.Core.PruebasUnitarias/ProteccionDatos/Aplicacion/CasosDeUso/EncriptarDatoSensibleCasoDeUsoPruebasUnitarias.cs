using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SaludSa.Seguridad.Core.ProteccionDatos.Aplicacion.CasosDeUso;
using SaludSa.Seguridad.Core.ProteccionDatos.Dominio.Servicios;

namespace SaludSa.Seguridad.Core.PruebasUnitarias.ProteccionDatos.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="EncriptarDatoSensibleCasoDeUso"/>.
/// </summary>
public class EncriptarDatoSensibleCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioProteccionDatos> _mockServicio = new();
    private readonly EncriptarDatoSensibleCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa el caso de uso con dependencias de prueba.
    /// </summary>
    public EncriptarDatoSensibleCasoDeUsoPruebasUnitarias()
    {
        _casoDeUso = new EncriptarDatoSensibleCasoDeUso(
            _mockServicio.Object,
            NullLogger<EncriptarDatoSensibleCasoDeUso>.Instance);
    }

    /// <summary>
    /// El constructor rechaza servicio nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConServicioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EncriptarDatoSensibleCasoDeUso(null!, NullLogger<EncriptarDatoSensibleCasoDeUso>.Instance));
        Assert.Equal("servicioProteccionDatos", ex.ParamName);
    }

    /// <summary>
    /// El constructor rechaza logger nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EncriptarDatoSensibleCasoDeUso(_mockServicio.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    /// <summary>
    /// Dato plano vacío no es válido.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EjecutarAsync_ConDatoPlanoVacio_DeberiaLanzarArgumentException(string datoPlano)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(datoPlano, "proposito"));
    }

    /// <summary>
    /// Propósito vacío no es válido.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConPropositoVacio_DeberiaLanzarArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync("secreto", "  "));
    }

    /// <summary>
    /// Delegación correcta al servicio de protección de datos.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConEntradaValida_DeberiaRetornarCifradoDelServicio()
    {
        _mockServicio
            .Setup(s => s.Encriptar("texto", "p1"))
            .Returns("cipher");

        var resultado = await _casoDeUso.EjecutarAsync("texto", "p1");

        Assert.Equal("cipher", resultado);
        _mockServicio.Verify(s => s.Encriptar("texto", "p1"), Times.Once);
    }
}
