namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para consultar ventas por número de identificación del cliente
/// </summary>
public class ConsultarVentasPorClienteRequest
{
    /// <summary>
    /// Número de identificación del cliente (requerido)
    /// </summary>
    public string NumeroIdentificacion { get; set; } = string.Empty;

    /// <summary>
    /// ID del sponsor (opcional)
    /// </summary>
    public int? IdSponsor { get; set; }
}
