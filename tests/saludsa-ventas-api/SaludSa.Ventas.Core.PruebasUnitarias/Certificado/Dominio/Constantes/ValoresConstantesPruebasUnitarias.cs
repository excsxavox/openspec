using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Dominio.Constantes;

/// <summary>
/// Pruebas unitarias para <see cref="ValoresConstantes"/>.
/// Verifica las constantes usadas en digitalización (tipo y estado por defecto).
/// </summary>
public class ValoresConstantesPruebasUnitarias
{
    [Fact]
    public void IdCatTipoDocumentoDigitalizacion_DeberiaSerDIGITALIZACION()
    {
        Assert.Equal("DIGITALIZACION", ValoresConstantes.IdCatTipoDocumentoDigitalizacion);
    }

    [Fact]
    public void IdCatEstadoDocumentoCargado_DeberiaSerCARGADO()
    {
        Assert.Equal("CARGADO", ValoresConstantes.IdCatEstadoDocumentoCargado);
    }

    [Fact]
    public void IdCatTipoDocumentoCertificado_DeberiaSerCERTIFICADO()
    {
        Assert.Equal("CERTIFICADO", ValoresConstantes.IdCatTipoDocumentoCertificado);
    }
}
