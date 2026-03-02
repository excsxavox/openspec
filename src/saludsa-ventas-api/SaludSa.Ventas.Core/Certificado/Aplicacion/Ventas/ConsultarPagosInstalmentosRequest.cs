namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para consultar pagos e instalmentos por ID de contrato Affinity.
/// </summary>
/// <param name="IdContratoAffinity">ID del contrato en Affinity (obligatorio).</param>
public record ConsultarPagosInstalmentosRequest(long IdContratoAffinity);
