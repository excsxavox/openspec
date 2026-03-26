using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// Datos para construir request enriquecido con registro
/// </summary>
public sealed record DatosRequestEnriquecidoConRegistro(
    GenerarCertificadoDesdeVentaRequest Request,
    Venta Venta,
    int IdEmpresa,
    DatosRegistroAffinity DatosRegistro,
    string? NumeroCertificado,
    long? IdContratoAffinity,
    string? PlanNombre,
    Guid? IdUsuario,
    DatosCliente? DatosContratante = null, // Datos del contratante para usar como solicitante en el certificado
    string? AseguradoNombresCompletos = null, // Nombre completo del asegurado (representante legal) para bienes
    string? AseguradoEmail = null, // Email del asegurado para bienes
    string? AseguradoTelefono = null, // Teléfono del asegurado para bienes
    string? AseguradoCiudad = null, // Ciudad del asegurado para bienes
    string? AseguradoIdentificacion = null, // Identificación del asegurado (representante legal) para bienes
    string? SolicitanteDireccion = null, // Dirección del solicitante (contratante) para bienes
    string? SolicitanteEmail = null, // Email del solicitante (contratante) para bienes
    string? DireccionAsegurada = null, // Dirección del inmueble asegurado (CallePrincipal, CalleSecundaria, Sector) para bienes
    string? DireccionCallePrincipal = null,
    string? DireccionCalleSecundaria = null,
    string? DireccionSector = null,
    string? DireccionNombreConjunto = null,
    string? DireccionNumeroManzana = null,
    string? DireccionNumeroCasa = null,
    string? DireccionNumeracion = null,
    // Propiedades de cobertura del plan (is_content_covered e is_structure_covered del catálogo)
    bool? IsContentCovered = null,
    bool? IsStructureCovered = null,
    string? HtmlCoberturas = null,
    // Datos de agencia/asesor/inmueble
    string? CiudadAgencia = null,
    string? NombreAsesor = null,
    string? TipoEstructura = null,
    // Datos adicionales resueltos desde catálogos
    string? Genero = null,
    string? Provincia = null,
    DateTime? FechaFinVigencia = null);
