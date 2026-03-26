using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
// Usar clases compartidas de SaludSa.Compartido para eliminar duplicación
using AffinityPersonaRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityPersonaRequest;
using AffinityPhoneRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityPhoneRequest;
using AffinityHolderRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityHolderRequest;
using AffinityPropiedadRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityPropiedadRequest;
using AffinityTelephoneRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityTelephoneRequest;
using AffinityBillingRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityBillingRequest;
using AffinitySubsidiaryRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinitySubsidiaryRequest;
using AffinityAccountRequest = SaludSa.Compartido.Aplicacion.DTOs.AffinityAccountRequest;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

#region RegistrarPersona

/// <summary>
/// Request que recibe del frontend para registrar una persona
/// </summary>
public record RegistrarPersonaRequest(
    [Required] string CodigoIdentificacion,
    [Required] string Identificacion,
    [Required] string Nombre,
    [Required] string Apellido,
    int GeneroId,
    string FechaNacimiento,
    int ProvinciaId,
    int VendedorId,
    int? ZonificacionId,
    int CiudadId,
    string Direccion,
    string Telefono,
    [Required] string TipoTelefonoAcronimo,
    string Email,
    int DetallePlanId,
    int TipoCuentaId,
    string NumeroCuenta,
    bool AceptacionDigital,
    // Titular de la cuenta (opcional)
    TitularRequest? Titular
);

/// <summary>
/// Datos del titular de la cuenta (frontend)
/// </summary>
public record TitularRequest(
    [Required] string CodigoIdentificacion,
    string Identificacion,
    string Nombre,
    string Apellido,
    int GeneroId,
    string FechaNacimiento,
    int ProvinciaId,
    int CiudadId,
    string Direccion,
    string Telefono,
    [Required] string TipoTelefonoAcronimo,
    string Email
);

// Clases AffinityPersonaRequest, AffinityPhoneRequest y AffinityHolderRequest 
// ahora se usan desde SaludSa.Compartido.Aplicacion.DTOs para eliminar duplicación

/// <summary>
/// Response de Affinity para registro de persona
/// </summary>
public class RegistrarPersonaResponse
{
    [JsonPropertyName("contract_id")]
    public long? ContractId { get; set; }

    [JsonPropertyName("persona_id")]
    public long? PersonaId { get; set; }

    [JsonPropertyName("policy_number")]
    public string? NumeroPoliza { get; set; }

    [JsonPropertyName("certificate_number")]
    public string? NumeroCertificado { get; set; }

    /// <summary>
    /// Identificador del estado del contrato en Affinity. Ventas lo persiste en EstadoAffinity.
    /// </summary>
    [JsonPropertyName("contract_status_id")]
    public int? ContractStatusId { get; set; }

    [JsonPropertyName("message")]
    public string? Mensaje { get; set; }
}

/// <summary>
/// Resultado de la operación de registrar persona
/// </summary>
public record RegistrarPersonaResultado(
    bool Exitoso,
    RegistrarPersonaResponse? Data = null,
    string? MensajeError = null,
    List<string>? Errores = null,
    string? JsonRespuesta = null
);

#endregion

#region RegistrarPropiedad

/// <summary>
/// Request que recibe del frontend para registrar una propiedad
/// </summary>
public record RegistrarPropiedadRequest(
    [Required] string CodigoIdentificacion,
    [Required] string Identificacion,
    [Required] string Nombre,
    [Required] string Apellido,
    string? FechaNacimiento,
    int VendedorId,
    int DetallePlanId,
    int ProvinciaId,
    int CiudadId,
    int? TipoCuentaId,
    string? NumeroCuenta,
    bool TieneCoberturaContenido,
    bool TieneCoberturaEstructura,
    int? EstructuraId,
    string? NombreNegocio,
    string Direccion,
    string Email,
    int? CuentaOnlineId,
    string? AnoConstruccion,
    int? NumeroPisos,
    string Telefono,
    [Required] int TipoTelefonoId,
    string? CallesPrincipales,
    string? Numeracion,
    // Datos de facturación
    FacturacionRequest? Facturacion,
    // Sucursales
    List<SucursalRequest>? Sucursales
);

/// <summary>
/// Datos de facturación para propiedad (frontend)
/// </summary>
public record FacturacionRequest(
    [Required] string CodigoIdentificacion,
    string Identificacion,
    string Nombre,
    string Apellido,
    int CiudadId,
    string Direccion,
    string Email,
    int? ProvinciaTelefonoId,
    string Telefono
);

/// <summary>
/// Datos de sucursal para propiedad (frontend)
/// </summary>
public record SucursalRequest(
    int CiudadId,
    string Direccion,
    decimal? PorcentajeContenido,
    decimal? PorcentajeEstructura,
    string? CallePrincipal,
    string? Numeracion,
    string? CalleSecundaria,
    string? Sector,
    string? InformacionAdicional,
    List<int>? MaterialesEstructura
);

// Clases AffinityPropiedadRequest, AffinityAccountRequest, AffinityTelephoneRequest, 
// AffinityBillingRequest y AffinitySubsidiaryRequest ahora se usan desde 
// SaludSa.Compartido.Aplicacion.DTOs para eliminar duplicación

/// <summary>
/// Response de Affinity para registro de propiedad
/// </summary>
public class RegistrarPropiedadResponse
{
    [JsonPropertyName("contract_id")]
    public long? ContractId { get; set; }

    [JsonPropertyName("certificate_number")]
    public string? NumeroCertificado { get; set; }

    [JsonPropertyName("contract_status_id")]
    public int? ContractStatusId { get; set; }

    [JsonPropertyName("policy_number")]
    public string? NumeroPoliza { get; set; }

    [JsonPropertyName("message")]
    public string? Mensaje { get; set; }
}

/// <summary>
/// Resultado de la operación de registrar propiedad
/// </summary>
public record RegistrarPropiedadResultado(
    bool Exitoso,
    RegistrarPropiedadResponse? Data = null,
    string? MensajeError = null,
    List<string>? Errores = null,
    string? JsonRespuesta = null  // Contenido completo de la respuesta de Affinity para errores
);

#endregion

#region ObtenerPlantillasCertificado

/// <summary>
/// Request para obtener plantillas de certificado desde Affinity
/// </summary>
public record ObtenerPlantillasCertificadoRequest(
    long ClientTypeId,
    long PlanId,
    long PaymentTypeId
);

/// <summary>
/// Resultado de obtener plantillas de certificado
/// </summary>
public record ObtenerPlantillasCertificadoResultado(
    bool Exitoso,
    List<string>? PlantillasHtml = null,
    string? MensajeError = null
);

#endregion ObtenerPlantillasCertificado

