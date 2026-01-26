using System.ComponentModel.DataAnnotations;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// Request simplificado para generar un certificado desde una venta existente
/// Solo requiere el ID de la venta.
/// Todos los demás datos se obtienen automáticamente desde la base de datos.
/// El IdAffinity se obtiene desde CompaniaNegocio usando el IdCompania de la venta mediante gRPC.
/// </summary>
public record GenerarCertificadoDesdeVentaRequest(
    /// <summary>
    /// ID de la venta asociada al certificado (requerido)
    /// </summary>
    [Required(ErrorMessage = "El ID de la venta es requerido")]
    Guid IdVentas
);
