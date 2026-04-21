using Microsoft.Extensions.Logging.Abstractions;
using SaludSa.Seguridad.Core.ProteccionDatos.Aplicacion.CasosDeUso;

namespace SaludSa.Seguridad.Core.PruebasUnitarias.ProteccionDatos.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="RotarClavesCasoDeUso"/>.
/// </summary>
public class RotarClavesCasoDeUsoPruebasUnitarias
{
    /// <summary>
    /// El constructor rechaza logger nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new RotarClavesCasoDeUso(null!));
        Assert.Equal("logger", ex.ParamName);
    }

    /// <summary>
    /// La rotación manual completa sin error (solo trazas).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_DeberiaCompletar()
    {
        var caso = new RotarClavesCasoDeUso(NullLogger<RotarClavesCasoDeUso>.Instance);
        await caso.EjecutarAsync();
    }
}
