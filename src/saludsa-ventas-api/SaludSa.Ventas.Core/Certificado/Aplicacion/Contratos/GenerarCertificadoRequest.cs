using System.ComponentModel.DataAnnotations;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// Request para generar un certificado con datos reales
/// </summary>
public class GenerarCertificadoRequest
{
    // ===== PARÁMETROS PARA CONSULTAR AFFINITY (REQUERIDOS) =====
    
    [Required(ErrorMessage = "El ID de la empresa es requerido")]
    public int EmpresaId { get; set; }

    [Required(ErrorMessage = "El tipo de cliente es requerido")]
    public int ClientTypeId { get; set; }

    [Required(ErrorMessage = "El ID del plan es requerido")]
    public int PlanId { get; set; }

    [Required(ErrorMessage = "El tipo de pago es requerido")]
    public int PaymentTypeId { get; set; }

    // ===== DATOS DEL CLIENTE (OPCIONALES) =====
    
    /// <summary>
    /// Nombres completos del cliente (para @prmNombres)
    /// </summary>
    public string? NombresCompletos { get; set; }

    /// <summary>
    /// Solo nombres sin apellidos (para @prmSoloNombres)
    /// </summary>
    public string? SoloNombres { get; set; }

    /// <summary>
    /// Solo apellidos sin nombres (para @prmSoloApellidos)
    /// </summary>
    public string? SoloApellidos { get; set; }

    /// <summary>
    /// Número de identificación (para @prmIdentificacion)
    /// </summary>
    public string? NumeroIdentificacion { get; set; }

    /// <summary>
    /// Tipo de identificación: CEDULA, RUC, PASAPORTE (para @prmTipoIdentificacion)
    /// </summary>
    public string? TipoIdentificacion { get; set; }

    /// <summary>
    /// Fecha de nacimiento (para @prmFechaNacimiento)
    /// </summary>
    public DateTime? FechaNacimiento { get; set; }

    // ===== DATOS DEL PLAN Y PÓLIZA (OPCIONALES) =====
    
    /// <summary>
    /// Nombre del plan (para @prmPlan)
    /// </summary>
    public string? NombrePlan { get; set; }

    /// <summary>
    /// Número de póliza (para @prmNPoliza)
    /// </summary>
    public string? NumeroPoliza { get; set; }

    /// <summary>
    /// Precio mensual del plan (para @prmPrecio)
    /// </summary>
    public decimal? PrecioMensual { get; set; }

    /// <summary>
    /// HTML con las coberturas del plan (para @prmCoberturas)
    /// </summary>
    public string? HtmlCoberturas { get; set; }

    /// <summary>
    /// Código de la imagen del plan (para @imgxplan)
    /// </summary>
    public string? CodigoImagenPlan { get; set; }

    // ===== DATOS DE CUENTA BANCARIA (OPCIONALES) =====
    
    /// <summary>
    /// Tipo de cuenta: AHORROS, CORRIENTE (para @prmTipoCuenta)
    /// </summary>
    public string? TipoCuenta { get; set; }

    /// <summary>
    /// Número de cuenta bancaria (para @prmNCuenta)
    /// </summary>
    public string? NumeroCuenta { get; set; }

    // ===== RECURSOS (OPCIONALES) =====
    
    /// <summary>
    /// Directorio base para recursos (para @directorio)
    /// </summary>
    public string? DirectorioBase { get; set; }

    /// <summary>
    /// URL de la firma del cliente (para @prmFirma)
    /// </summary>
    public string? UrlFirma { get; set; }
}

