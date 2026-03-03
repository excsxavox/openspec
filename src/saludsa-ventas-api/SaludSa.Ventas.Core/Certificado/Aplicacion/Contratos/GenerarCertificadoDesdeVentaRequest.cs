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
    Guid IdVentas,
    /// <summary>
    /// ID del detalle del catálogo CLASIFICACION_TIPO_VENTA (venta digital u oficina).
    /// Ej. VENTA DIGITAL: 950739DF-64DB-4E6D-952E-351310A3BFA0, VENTA OFICINA: 0DFAC77C-49F6-4609-B152-7F50BECF916B.
    /// </summary>
    Guid? ClasificacionTipoVenta = null,
    /// <summary>
    /// true = venta digital (has_digital_acceptance en Affinity), false = venta en oficina.
    /// Enviado por el front según el botón pulsado.
    /// </summary>
    bool? HasDigitalAcceptance = null
);
