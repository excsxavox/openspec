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
    
    /// <summary>
    /// Tipo de cliente: 1 = contratante igual a titular, 2 = contratante diferente de titular
    /// </summary>
    [Required(ErrorMessage = "El tipo de cliente es requerido")]
    long idTipoCliente,
    
    /// <summary>
    /// Identificador del plan en el catálogo de Affinity
    /// </summary>
    [Required(ErrorMessage = "El ID del plan es requerido")]
    long idPlan,
    
    /// <summary>
    /// Tipo de pago: determina si es mensual, anual u otra periodicidad
    /// </summary>
    [Required(ErrorMessage = "El tipo de pago es requerido")]
    long idTipoPago,
    
    /// <summary>
    /// Identificador del grupo de producto al que pertenece el plan
    /// </summary>
    [Required(ErrorMessage = "El ID del grupo de producto es requerido")]
    long IdGrupoProducto,
    
    /// <summary>
    /// Nombres y apellidos completos del solicitante (contratante)
    /// </summary>
    string? NombresCompletos = null,
    
    /// <summary>
    /// Solo los nombres del solicitante (sin apellidos)
    /// </summary>
    string? SoloNombres = null,
    
    /// <summary>
    /// Solo los apellidos del solicitante (sin nombres)
    /// </summary>
    string? SoloApellidos = null,
    
    /// <summary>
    /// Número de identificación del solicitante (cédula, RUC, pasaporte)
    /// </summary>
    string? NumeroIdentificacion = null,
    
    /// <summary>
    /// Tipo de identificación del solicitante en formato largo (ej: "CEDULA DE IDENTIDAD")
    /// </summary>
    string? TipoIdentificacion = null,
    
    /// <summary>
    /// Tipo de identificación en formato corto (ej: "CEDULA")
    /// </summary>
    string? TipoIdentificacion2 = null,
    
    /// <summary>
    /// Número de identificación del segundo interviniente (titular cuando contratante != titular, o facturación)
    /// </summary>
    string? NumeroIdentificacion2 = null,
    
    /// <summary>
    /// Fecha de nacimiento del solicitante
    /// </summary>
    DateTime? FechaNacimiento = null,
    
    /// <summary>
    /// Nombres completos del asegurado (representante legal en planes de bienes)
    /// </summary>
    string? AseguradoNombresCompletos = null,
    
    /// <summary>
    /// Correo electrónico del asegurado
    /// </summary>
    string? AseguradoEmail = null,
    
    /// <summary>
    /// Teléfono o celular del asegurado
    /// </summary>
    string? AseguradoTelefono = null,
    
    /// <summary>
    /// Ciudad de residencia del asegurado
    /// </summary>
    string? AseguradoCiudad = null,
    
    /// <summary>
    /// Dirección del solicitante (contratante) para planes de bienes
    /// </summary>
    string? SolicitanteDireccion = null,

    /// <summary>
    /// Dirección asegurada del inmueble (CallePrincipal, CalleSecundaria, Sector desde Ventas.Inmuebles).
    /// Aplica solo para planes de bienes.
    /// </summary>
    string? DireccionAsegurada = null,

    /// <summary>Calle principal del inmueble asegurado (para plantillas con variable por campo).</summary>
    string? DireccionCallePrincipal = null,
    /// <summary>Calle secundaria del inmueble asegurado.</summary>
    string? DireccionCalleSecundaria = null,
    /// <summary>Sector del inmueble asegurado.</summary>
    string? DireccionSector = null,
    /// <summary>Nombre del conjunto del inmueble asegurado.</summary>
    string? DireccionNombreConjunto = null,
    /// <summary>Número de manzana del inmueble asegurado.</summary>
    string? DireccionNumeroManzana = null,
    /// <summary>Número de casa del inmueble asegurado (o "S/N" si está vacío).</summary>
    string? DireccionNumeroCasa = null,
    /// <summary>Numeración del inmueble asegurado (campo 7 de dirección asegurada; "S/N" si está vacío).</summary>
    string? DireccionNumeracion = null,

    /// <summary>
    /// Correo electrónico del solicitante (contratante)
    /// </summary>
    string? SolicitanteEmail = null,
    
    /// <summary>
    /// Nombre comercial del plan contratado
    /// </summary>
    string? NombrePlan = null,
    
    /// <summary>
    /// Indica si el plan cubre contenido del inmueble (aplica solo para bienes)
    /// </summary>
    bool? IsContentCovered = null,
    
    /// <summary>
    /// Indica si el plan cubre la estructura del inmueble (aplica solo para bienes)
    /// </summary>
    bool? IsStructureCovered = null,
    
    /// <summary>
    /// Número de póliza (IdContratoAffinity como string) para mostrar en el certificado
    /// </summary>
    string? NumeroPoliza = null,
    
    /// <summary>
    /// Monto de la prima mensual del plan
    /// </summary>
    decimal? PrecioMensual = null,
    
    /// <summary>
    /// HTML con el detalle de coberturas del plan para insertar en la plantilla
    /// </summary>
    string? HtmlCoberturas = null,
    
    /// <summary>
    /// Descripción del tipo de cuenta bancaria (ej: "Ahorros", "Corriente")
    /// </summary>
    string? TipoCuenta = null,
    
    /// <summary>
    /// Número de cuenta bancaria para débito
    /// </summary>
    string? NumeroCuenta = null,
    
    /// <summary>
    /// URL base del CDN para imágenes del certificado
    /// </summary>
    string? DirectorioBase = null,
    
    /// <summary>
    /// Nombre de la ciudad de la agencia/sucursal (obtenido desde tabla Lugar vía gRPC Usuarios)
    /// </summary>
    string? CiudadAgencia = null,
    
    /// <summary>
    /// Nombre completo del asesor que creó la venta (obtenido desde UsuarioCreacion vía gRPC Usuarios)
    /// </summary>
    string? NombreAsesor = null,
    
    /// <summary>
    /// Tipo de estructura del inmueble (obtenido desde IdCatTipoBien del inmueble vía catálogo TIPO_ESTRUCTURAS)
    /// </summary>
    string? TipoEstructura = null,
    
    /// <summary>
    /// Descripción del género del titular (obtenido desde IdCatGenero del Cliente vía catálogo GENEROS)
    /// </summary>
    string? Genero = null,
    
    /// <summary>
    /// Nombre de la provincia del interviniente (obtenido desde IdCatProvincia del Interviniente vía catálogo PROVINCIAS)
    /// </summary>
    string? Provincia = null,
    
    /// <summary>
    /// Fecha de fin de vigencia de la cobertura (obtenido desde CoberturaHasta de la tabla Ventas)
    /// </summary>
    DateTime? FechaFinVigencia = null,
    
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
    int? IdContratoAffinity = null,

    /// <summary>
    /// Razón social del interviniente (empresa/contratante). Procede de la tabla Interviniente.
    /// Se usa para @prmEmpresa y @prmNombreEmpresa (Nombre de la compañía) en plantillas de certificado.
    /// </summary>
    string? RazonSocial = null,

    /// <summary>
    /// Giro de negocio del interviniente (empresas). Procede de la tabla Interviniente.
    /// Se usa para @prmGiroNegocio en plantillas de certificado.
    /// </summary>
    string? GiroNegocio = null
);
