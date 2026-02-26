using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener citas desde CustomerSupport API (endpoint appointment)
/// </summary>
public interface IObtenerCitasCustomerSupportCasoDeUso : ICasoDeUso<string, List<CitaCustomerSupportDto>>
{
}
