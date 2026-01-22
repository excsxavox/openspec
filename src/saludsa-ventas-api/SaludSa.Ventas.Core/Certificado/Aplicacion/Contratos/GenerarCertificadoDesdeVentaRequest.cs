using System.ComponentModel.DataAnnotations;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// Request simplificado para generar un certificado desde una venta existente
/// Solo requiere el ID de la venta y opcionalmente el ID de la empresa
/// Todos los demás datos se obtienen automáticamente desde la base de datos
/// </summary>
public record GenerarCertificadoDesdeVentaRequest(
    /// <summary>
    /// ID de la venta asociada al certificado (requerido)
    /// </summary>
    [Required(ErrorMessage = "El ID de la venta es requerido")]
    Guid IdVentas,
    
    /// <summary>
    /// ID de la empresa (idAffinity). Si es null, se obtiene del token.
    /// </summary>
    int? idEmpresa = null
);
