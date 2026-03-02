namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Respuesta de la consulta de pagos e instalmentos por contrato Affinity.
/// </summary>
/// <param name="Pagos">Datos de pagos e instalmentos; null si no hay datos o hay error en el servicio externo.</param>
public record ConsultarPagosInstalmentosResponse(PagosInstalmentosDto? Pagos);
