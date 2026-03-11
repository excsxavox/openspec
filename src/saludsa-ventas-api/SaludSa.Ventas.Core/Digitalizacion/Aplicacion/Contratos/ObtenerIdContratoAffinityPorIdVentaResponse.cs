namespace SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;

/// <summary>
/// Respuesta de la consulta de IdContratoAffinity por idVenta.
/// </summary>
/// <param name="IdContratoAffinity">ID de contrato Affinity asociado a la venta; null si la venta no existe o no tiene contrato.</param>
public record ObtenerIdContratoAffinityPorIdVentaResponse(long? IdContratoAffinity);

