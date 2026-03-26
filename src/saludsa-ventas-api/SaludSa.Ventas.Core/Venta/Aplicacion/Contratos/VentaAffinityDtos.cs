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

namespace SaludSa.Ventas.Nucleo.Venta.Aplicacion.Contratos;

#region RegistrarPersonaAffinity

/// <summary>
/// Request que recibe del frontend para registrar una persona en Affinity
/// </summary>
public record RegistrarPersonaAffinityRequest(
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
    TitularAffinityRequest? Titular
);

/// <summary>
/// Datos del titular de la cuenta (frontend)
/// </summary>
public record TitularAffinityRequest(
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

// Clases AffinityPersonaRequest, PhoneRequest y HolderRequest ahora se usan desde Catalogos.Core para eliminar duplicación

/// <summary>
/// Response de Affinity para registro de persona
/// </summary>
public class RegistrarPersonaAffinityResponse
{
    [JsonPropertyName("contract_id")]
    public long? ContractId { get; set; }

    [JsonPropertyName("person_id")]
    public long? PersonaId { get; set; }

    [JsonPropertyName("policy_number")]
    public string? NumeroPoliza { get; set; }

    [JsonPropertyName("certificate_number")]
    public string? NumeroCertificado { get; set; }

    /// <summary>
    /// Identificador del estado del contrato en Affinity (contract_status_id). Se persiste en Ventas como IdEstadoAffinity.
    /// </summary>
    [JsonPropertyName("contract_status_id")]
    public int? ContractStatusId { get; set; }

    [JsonPropertyName("message")]
    public string? Mensaje { get; set; }
}

/// <summary>
/// Resultado de la operación de registrar persona
/// </summary>
public record RegistrarPersonaAffinityResultado(
    bool Exitoso,
    RegistrarPersonaAffinityResponse? Data = null,
    string? MensajeError = null,
    List<string>? Errores = null
);

#endregion

#region RegistrarPropiedadAffinity

/// <summary>
/// Request que recibe del frontend para registrar una propiedad en Affinity
/// </summary>
public record RegistrarPropiedadAffinityRequest(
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
    FacturacionAffinityRequest? Facturacion,
    // Sucursales
    List<SucursalAffinityRequest>? Sucursales
);

/// <summary>
/// Datos de facturación para propiedad (frontend)
/// </summary>
public record FacturacionAffinityRequest(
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
public record SucursalAffinityRequest(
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

// Clases AffinityPropiedadRequest, AffinityTelephoneRequest, AffinityBillingRequest y AffinitySubsidiaryRequest 
// ahora se usan desde Catalogos.Core para eliminar duplicación (ver aliases al inicio del archivo)

/// <summary>
/// Response de Affinity para registro de propiedad
/// </summary>
public class RegistrarPropiedadAffinityResponse
{
    [JsonPropertyName("contract_id")]
    public long? ContractId { get; set; }

    [JsonPropertyName("certificate_number")]
    public string? NumeroCertificado { get; set; }

    [JsonPropertyName("policy_number")]
    public string? NumeroPoliza { get; set; }

    [JsonPropertyName("message")]
    public string? Mensaje { get; set; }
}

/// <summary>
/// Resultado de la operación de registrar propiedad
/// </summary>
public record RegistrarPropiedadAffinityResultado(
    bool Exitoso,
    RegistrarPropiedadAffinityResponse? Data = null,
    string? MensajeError = null,
    List<string>? Errores = null
);

#endregion


