using System.ComponentModel.DataAnnotations;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// Request para generar un certificado con datos reales
/// </summary>
public record GenerarCertificadoRequest(
    /// <summary>
    /// ID de la empresa (idAffinity). Puede ser null si no está configurado en la compañía.
    /// </summary>
    long? idEmpresa,
    
    [Required(ErrorMessage = "El tipo de cliente es requerido")]
    long idTipoCliente,
    
    [Required(ErrorMessage = "El ID del plan es requerido")]
    long idPlan,
    
    [Required(ErrorMessage = "El tipo de pago es requerido")]
    long idTipoPago,
    
    [Required(ErrorMessage = "El ID del grupo de producto es requerido")]
    long IdGrupoProducto,
    
    string? NombresCompletos = null,
    string? SoloNombres = null,
    string? SoloApellidos = null,
    string? NumeroIdentificacion = null,
    string? TipoIdentificacion = null,
    string? TipoIdentificacion2 = null, // Versión corta del tipo (ej: "CEDULA")
    string? NumeroIdentificacion2 = null, // Número de identificación para segunda instancia
    DateTime? FechaNacimiento = null,
    
    // Datos del asegurado (representante legal) para bienes
    string? AseguradoNombresCompletos = null,
    string? AseguradoEmail = null,
    string? AseguradoTelefono = null,
    string? AseguradoCiudad = null,
    
    // Datos adicionales del solicitante (contratante) para bienes
    string? SolicitanteDireccion = null,
    string? SolicitanteEmail = null,
    string? NombrePlan = null,
    bool? IsContentCovered = null,
    bool? IsStructureCovered = null,
    string? NumeroPoliza = null,
    decimal? PrecioMensual = null,
    string? HtmlCoberturas = null,
    string? TipoCuenta = null,
    string? NumeroCuenta = null,
    string? DirectorioBase = null,
    
    /// <summary>
    /// Indica si el certificado es una reimpresión (ya fue generado previamente con número de certificado).
    /// Si es true, se aplica marca de agua. Si es false, el certificado se genera sin marca de agua.
    /// </summary>
    bool EsReimpresion = false,
    
    /// <summary>
    /// Número de certificado para reemplazar en las plantillas.
    /// Reemplaza el placeholder "Nro. de Certificado: __________"
    /// Si se proporciona, el PDF se guardará en Blob Storage y se actualizará el campo Repositorio en la tabla Documentos.
    /// </summary>
    string? NumeroCertificado = null,
    
    /// <summary>
    /// ID de la venta asociada al certificado.
    /// Si se proporciona junto con NumeroCertificado, se creará o actualizará el registro en la tabla Documentos.
    /// </summary>
    Guid? IdVentas = null,
    
    /// <summary>
    /// ID del usuario que genera el certificado.
    /// Se utilizará en el campo IdGeneradoPorUsuario de la tabla Documentos.
    /// </summary>
    Guid? IdGeneradoPorUsuario = null,
    
    /// <summary>
    /// ID del contrato en Affinity.
    /// Se utilizará en el campo IdContratoAffinity de la tabla Documentos.
    /// </summary>
    int? IdContratoAffinity = null
);
