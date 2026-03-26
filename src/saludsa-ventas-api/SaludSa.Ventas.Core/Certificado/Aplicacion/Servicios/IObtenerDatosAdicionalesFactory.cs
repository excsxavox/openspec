using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Factory para obtener el caso de uso correcto según el tipo de plan
/// </summary>
public interface IObtenerDatosAdicionalesFactory
{
    /// <summary>
    /// Obtiene el caso de uso apropiado según el tipo de plan y si contratante == titular
    /// </summary>
    IObtenerDatosAdicionalesCasoDeUso ObtenerCasoDeUso(bool esPersona, long idTipoCliente);
}
