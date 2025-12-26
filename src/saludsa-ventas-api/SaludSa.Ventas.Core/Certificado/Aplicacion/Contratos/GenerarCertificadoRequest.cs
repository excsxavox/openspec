using System.ComponentModel.DataAnnotations;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// Request para generar un certificado con datos reales
/// </summary>
public record GenerarCertificadoRequest(
    [property: Required(ErrorMessage = "El ID de la empresa es requerido")]
    int idEmpresa,
    
    [property: Required(ErrorMessage = "El tipo de cliente es requerido")]
    int idTipoCliente,
    
    [property: Required(ErrorMessage = "El ID del plan es requerido")]
    int idPlan,
    
    [property: Required(ErrorMessage = "El tipo de pago es requerido")]
    int idTipoPago,
    
    string? NombresCompletos = null,
    string? SoloNombres = null,
    string? SoloApellidos = null,
    string? NumeroIdentificacion = null,
    string? TipoIdentificacion = null,
    DateTime? FechaNacimiento = null,
    string? NombrePlan = null,
    string? NumeroPoliza = null,
    decimal? PrecioMensual = null,
    string? HtmlCoberturas = null,
    string? CodigoImagenPlan = null,
    string? TipoCuenta = null,
    string? NumeroCuenta = null,
    string? DirectorioBase = null,
    string? UrlFirma = null
);
