using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener registros de control de calidad desde CustomerSupport API (endpoint qualityControl)
/// </summary>
public interface IObtenerControlCalidadCustomerSupportCasoDeUso : ICasoDeUso<string, List<ControlCalidadCustomerSupportDto>>
{
}
