using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener customer service desde CustomerSupport API (api/CustomerSupport/customerService?client_id=...)
/// </summary>
public interface IObtenerCustomerServiceCustomerSupportCasoDeUso
    : ICasoDeUso<string, ObtenerCustomerServiceCustomerSupportResultado>
{
}
