using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Factory para obtener el caso de uso correcto según el tipo de plan
/// </summary>
public class ObtenerDatosAdicionalesFactory : IObtenerDatosAdicionalesFactory
{
    private readonly IObtenerDatosAdicionalesBienesCasoDeUso _casoDeUsoBienes;
    private readonly IObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUso _casoDeUsoPersonaContratanteDiferente;
    private readonly IObtenerDatosAdicionalesPersonaContratanteIgualCasoDeUso _casoDeUsoPersonaContratanteIgual;

    public ObtenerDatosAdicionalesFactory(
        IObtenerDatosAdicionalesBienesCasoDeUso casoDeUsoBienes,
        IObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUso casoDeUsoPersonaContratanteDiferente,
        IObtenerDatosAdicionalesPersonaContratanteIgualCasoDeUso casoDeUsoPersonaContratanteIgual)
    {
        _casoDeUsoBienes = casoDeUsoBienes ?? throw new ArgumentNullException(nameof(casoDeUsoBienes));
        _casoDeUsoPersonaContratanteDiferente = casoDeUsoPersonaContratanteDiferente ?? throw new ArgumentNullException(nameof(casoDeUsoPersonaContratanteDiferente));
        _casoDeUsoPersonaContratanteIgual = casoDeUsoPersonaContratanteIgual ?? throw new ArgumentNullException(nameof(casoDeUsoPersonaContratanteIgual));
    }

    public IObtenerDatosAdicionalesCasoDeUso ObtenerCasoDeUso(bool esPersona, long idTipoCliente)
    {
        if (!esPersona)
        {
            return _casoDeUsoBienes;
        }
        
        if (idTipoCliente == ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes)
        {
            return _casoDeUsoPersonaContratanteDiferente;
        }
        
        return _casoDeUsoPersonaContratanteIgual;
    }
}
