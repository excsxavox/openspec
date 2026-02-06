using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para cambiar el plan de una venta
/// </summary>
public interface ICambiarPlanCasoDeUso
{
    /// <summary>
    /// Ejecuta el cambio de plan de una venta
    /// </summary>
    /// <param name="request">Request con ID de venta actual y datos de nueva venta</param>
    /// <param name="idCompania">ID de la compañía obtenido del token JWT</param>
    /// <param name="usuarioAuditoria">Usuario de auditoría obtenido del token JWT</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado con la nueva venta creada y la venta cancelada</returns>
    Task<Resultado<CambiarPlanResponse>> EjecutarAsync(
        CambiarPlanRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default);
}
