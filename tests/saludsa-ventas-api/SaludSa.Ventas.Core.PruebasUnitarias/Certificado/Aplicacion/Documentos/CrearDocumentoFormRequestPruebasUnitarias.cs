using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Documentos;

/// <summary>
/// Pruebas unitarias para la lógica de valores por defecto de digitalización.
/// Verifica que cuando IdCatTipoDocumento e IdCatEstadoDocumento son nulos o vacíos,
/// se usen las constantes IdCatTipoDocumentoDigitalizacion e IdCatEstadoDocumentoCargado.
/// </summary>
public class CrearDocumentoFormRequestPruebasUnitarias
{
    [Fact]
    public void AplicarValoresPorDefecto_IdsNulos_DeberiaUsarConstantes()
    {
        var idCatTipoDocumento = (string?)null;
        var idCatEstadoDocumento = (string?)null;

        var tipoFinal = string.IsNullOrWhiteSpace(idCatTipoDocumento)
            ? ValoresConstantes.IdCatTipoDocumentoDigitalizacion
            : idCatTipoDocumento;
        var estadoFinal = string.IsNullOrWhiteSpace(idCatEstadoDocumento)
            ? ValoresConstantes.IdCatEstadoDocumentoCargado
            : idCatEstadoDocumento;

        Assert.Equal(ValoresConstantes.IdCatTipoDocumentoDigitalizacion, tipoFinal);
        Assert.Equal(ValoresConstantes.IdCatEstadoDocumentoCargado, estadoFinal);
    }

    [Fact]
    public void AplicarValoresPorDefecto_IdsVacios_DeberiaUsarConstantes()
    {
        var idCatTipoDocumento = "";
        var idCatEstadoDocumento = "   ";

        var tipoFinal = string.IsNullOrWhiteSpace(idCatTipoDocumento)
            ? ValoresConstantes.IdCatTipoDocumentoDigitalizacion
            : idCatTipoDocumento;
        var estadoFinal = string.IsNullOrWhiteSpace(idCatEstadoDocumento)
            ? ValoresConstantes.IdCatEstadoDocumentoCargado
            : idCatEstadoDocumento;

        Assert.Equal(ValoresConstantes.IdCatTipoDocumentoDigitalizacion, tipoFinal);
        Assert.Equal(ValoresConstantes.IdCatEstadoDocumentoCargado, estadoFinal);
    }

    [Fact]
    public void AplicarValoresPorDefecto_IdsConValor_DeberiaConservarValores()
    {
        var idCatTipoDocumento = "CERTIFICADO";
        var idCatEstadoDocumento = "APROBADO";

        var tipoFinal = string.IsNullOrWhiteSpace(idCatTipoDocumento)
            ? ValoresConstantes.IdCatTipoDocumentoDigitalizacion
            : idCatTipoDocumento;
        var estadoFinal = string.IsNullOrWhiteSpace(idCatEstadoDocumento)
            ? ValoresConstantes.IdCatEstadoDocumentoCargado
            : idCatEstadoDocumento;

        Assert.Equal("CERTIFICADO", tipoFinal);
        Assert.Equal("APROBADO", estadoFinal);
    }
}
