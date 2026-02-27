using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener complaint desde CustomerSupport API (api/CustomerSupport/complaint/{id})
/// </summary>
public interface IObtenerComplaintCustomerSupportCasoDeUso
    : ICasoDeUso<string, ObtenerComplaintCustomerSupportResultado>
{
}
