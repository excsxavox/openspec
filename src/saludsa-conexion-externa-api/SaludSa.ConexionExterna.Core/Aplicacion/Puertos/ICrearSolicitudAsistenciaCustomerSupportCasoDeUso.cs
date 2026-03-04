using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para crear una solicitud de asistencia en CustomerSupport API (POST api/CustomerSupport/assistanceRequest)
/// </summary>
public interface ICrearSolicitudAsistenciaCustomerSupportCasoDeUso
    : ICasoDeUso<(int ContractId, int RequestTypeId, int UserId), CrearSolicitudAsistenciaCustomerSupportResultado>
{
}
