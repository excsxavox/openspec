using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener cancelaciones desde CustomerSupport API
/// </summary>
public interface IObtenerCancelacionesCustomerSupportCasoDeUso : ICasoDeUso<string, List<CancelacionCustomerSupportDto>>
{
}
