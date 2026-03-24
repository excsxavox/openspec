using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Digitalizacion;

/// <summary>
/// Cobertura de registros/DTOs de estructura Blob de digitalización en Ventas.Core.
/// </summary>
public class DigitalizacionEstructuraBlobRegistrosPruebasUnitarias
{
    [Fact]
    public void CrearEstructuraCarpetasBlobDigitalizacionResponse_DeberiaConservarListas()
    {
        var c = new List<string> { "c1" };
        var e = new List<string> { "e1" };
        var r = new CrearEstructuraCarpetasBlobDigitalizacionResponse("san", c, e);

        Assert.Equal("san", r.NombreCarpetaRaizSanitizado);
        Assert.Same(c, r.RutasMarcadoresCreadas);
        Assert.Same(e, r.RutasMarcadoresExistentes);
    }

    [Fact]
    public void CrearEstructuraVirtualBlobDigitalizacionSalida_DeberiaConservarListas()
    {
        var c = new List<string> { "x" };
        var e = new List<string> { "y" };
        var s = new CrearEstructuraVirtualBlobDigitalizacionSalida(c, e);

        Assert.Same(c, s.RutasMarcadoresCreadas);
        Assert.Same(e, s.RutasMarcadoresExistentes);
    }
}
