using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SaludSa.Seguridad.Core.ProteccionDatos.Aplicacion.CasosDeUso;
using SaludSa.Seguridad.Core.ProteccionDatos.Dominio.Servicios;

namespace SaludSa.Seguridad.Core.PruebasUnitarias.ProteccionDatos.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="DesencriptarDatoSensibleCasoDeUso"/>.
/// </summary>
public class DesencriptarDatoSensibleCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioProteccionDatos> _mockServicio = new();
    private readonly DesencriptarDatoSensibleCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa el caso de uso con dependencias de prueba.
    /// </summary>
    public DesencriptarDatoSensibleCasoDeUsoPruebasUnitarias()
    {
        _casoDeUso = new DesencriptarDatoSensibleCasoDeUso(
            _mockServicio.Object,
            NullLogger<DesencriptarDatoSensibleCasoDeUso>.Instance);
    }

    /// <summary>
    /// El constructor rechaza servicio nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConServicioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DesencriptarDatoSensibleCasoDeUso(null!, NullLogger<DesencriptarDatoSensibleCasoDeUso>.Instance));
        Assert.Equal("servicioProteccionDatos", ex.ParamName);
    }

    /// <summary>
    /// El constructor rechaza logger nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DesencriptarDatoSensibleCasoDeUso(_mockServicio.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    /// <summary>
    /// Dato cifrado vacío no es válido.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConDatoEncriptadoVacio_DeberiaLanzarArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync("", "p"));
    }

    /// <summary>
    /// Propósito vacío no es válido.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConPropositoVacio_DeberiaLanzarArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync("blob", "  "));
    }

    /// <summary>
    /// Delegación correcta al servicio de protección de datos.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConEntradaValida_DeberiaRetornarTextoPlano()
    {
        _mockServicio
            .Setup(s => s.Desencriptar("blob", "p1"))
            .Returns("plano");

        var resultado = await _casoDeUso.EjecutarAsync("blob", "p1");

        Assert.Equal("plano", resultado);
    }
}
