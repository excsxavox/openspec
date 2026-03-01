using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultar servicios al cliente
/// </summary>
public interface IConsultarServicioClienteCasoDeUso
{
    /// <summary>
    /// Ejecuta la consulta de servicios al cliente
    /// </summary>
    /// <param name="request">Request con idCliente opcional</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Estructura de respuesta (status, data con spouse y assistances_list, error, message)</returns>
    Task<ServiciosAsistenciaClienteResponse> EjecutarAsync(
        ConsultarServicioClienteRequest request,
        CancellationToken cancellationToken = default);
}
