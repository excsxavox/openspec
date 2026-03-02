using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener gestiones de atención al cliente desde CustomerSupport API (endpoint customerService)
/// </summary>
public interface IObtenerCustomerServiceCustomerSupportCasoDeUso : ICasoDeUso<string, List<CustomerServiceCustomerSupportDto>>
{
}
