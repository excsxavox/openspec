namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para consultar ventas por número de identificación o nombres/apellidos del cliente
/// El campo NumeroIdentificacion busca por: número de identificación exacto, número de identificación parcial (LIKE) y nombres/apellidos combinados (LIKE)
/// </summary>
public class ConsultarVentasPorClienteRequest
{
    /// <summary>
    /// Número de identificación o nombres/apellidos del cliente (requerido)
    /// Busca por número de identificación exacto, número de identificación parcial y nombres/apellidos combinados
    /// </summary>
    public string NumeroIdentificacion { get; set; } = string.Empty;

    /// <summary>
    /// ID del sponsor (opcional)
    /// </summary>
    public int? IdSponsor { get; set; }
}
