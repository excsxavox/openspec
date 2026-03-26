using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener servicios de asistencia por cliente y compañía desde CustomerSupport API (getAssistanceServicesByClientCompany)
/// </summary>
public interface IObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso
    : ICasoDeUso<(string ClientIdentification, string AssistanceCompanyId), ObtenerServiciosAsistenciaPorClienteCompaniaResultado>
{
}
