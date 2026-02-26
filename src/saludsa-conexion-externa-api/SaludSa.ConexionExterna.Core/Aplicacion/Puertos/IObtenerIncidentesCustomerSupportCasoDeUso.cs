using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener incidentes desde CustomerSupport API (endpoint incident)
/// </summary>
public interface IObtenerIncidentesCustomerSupportCasoDeUso : ICasoDeUso<string, List<IncidenteCustomerSupportDto>>
{
}
