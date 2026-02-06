using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultar ventas con información de clientes
/// </summary>
public interface IConsultarVentasConClienteCasoDeUso
{
    /// <summary>
    /// Ejecuta la consulta de ventas con información de clientes y filtros opcionales
    /// </summary>
    /// <param name="request">Request con los filtros de consulta</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con las ventas encontradas</returns>
    Task<RespuestaConsultaRepositorio<VentaConClienteDto>> EjecutarAsync(
        ConsultarVentasConFiltrosClienteRequest request,
        CancellationToken cancellationToken = default);
}
