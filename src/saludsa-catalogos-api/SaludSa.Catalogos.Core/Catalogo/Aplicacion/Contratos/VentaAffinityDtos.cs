using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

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

/// <summary>
/// Request que se envía a Affinity
/// Endpoint Affinity: POST /api/sales/person
/// </summary>
public class AffinityPersonaRequest
{
    [JsonPropertyName("identification_type")]
    [Required]
    public string IdentificationType { get; set; } = string.Empty;
    
    [JsonPropertyName("identification")]
    [Required]
    public string Identification { get; set; } = string.Empty;
    
    [JsonPropertyName("firstname")]
    [Required]
    public string Firstname { get; set; } = string.Empty;
    
    [JsonPropertyName("lastname")]
    [Required]
    public string Lastname { get; set; } = string.Empty;
    
    [JsonPropertyName("gender_id")]
    public int GenderId { get; set; }
    
    [JsonPropertyName("birthdate")]
    public string Birthdate { get; set; } = string.Empty;
    
    [JsonPropertyName("province_id")]
    public int ProvinceId { get; set; }
    
    [JsonPropertyName("seller_id")]
    public int SellerId { get; set; }
    
    [JsonPropertyName("zoning_id")]
    public int? ZoningId { get; set; }
    
    [JsonPropertyName("city_id")]
    public int CityId { get; set; }
    
    [JsonPropertyName("address")]
    public string Address { get; set; } = string.Empty;
    
    [JsonPropertyName("phones")]
    public List<PhoneRequest> Phones { get; set; } = new();
    
    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;
    
    [JsonPropertyName("detail_plan_id")]
    public int DetailPlanId { get; set; }
    
    [JsonPropertyName("account_type_id")]
    public int AccountTypeId { get; set; }
    
    [JsonPropertyName("account_number")]
    [Required]
    public string AccountNumber { get; set; } = string.Empty;
    
    [JsonPropertyName("has_digital_acceptance")]
    public bool HasDigitalAcceptance { get; set; }
    
    [JsonPropertyName("holder")]
    public HolderRequest? Holder { get; set; }
}

public class PhoneRequest
{
    [JsonPropertyName("acronym")]
    public string Acronym { get; set; } = string.Empty;
    
    [JsonPropertyName("phone_number")]
    public string PhoneNumber { get; set; } = string.Empty;
    
    public PhoneRequest() { }
    
    public PhoneRequest(string acronym, string phoneNumber)
    {
        Acronym = acronym;
        PhoneNumber = phoneNumber;
    }
}

public class HolderRequest
{
    [JsonPropertyName("identification_type")]
    public string IdentificationType { get; set; } = string.Empty;
    
    [JsonPropertyName("identification")]
    public string Identification { get; set; } = string.Empty;
    
    [JsonPropertyName("firstname")]
    public string Firstname { get; set; } = string.Empty;
    
    [JsonPropertyName("lastname")]
    public string Lastname { get; set; } = string.Empty;
    
    [JsonPropertyName("gender_id")]
    public int GenderId { get; set; }
    
    [JsonPropertyName("birthdate")]
    public string Birthdate { get; set; } = string.Empty;
    
    [JsonPropertyName("province_id")]
    public int ProvinceId { get; set; }
    
    [JsonPropertyName("city_id")]
    public int CityId { get; set; }
    
    [JsonPropertyName("address")]
    public string Address { get; set; } = string.Empty;
    
    [JsonPropertyName("phones")]
    public List<PhoneRequest> Phones { get; set; } = new();
    
    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;
}

/// <summary>
/// Response de Affinity para registro de persona
/// </summary>
public class RegistrarPersonaResponse
{
    [JsonPropertyName("venta_id")]
    public long? VentaId { get; set; }

    [JsonPropertyName("persona_id")]
    public long? PersonaId { get; set; }

    [JsonPropertyName("policy_number")]
    public string? NumeroPoliza { get; set; }

    [JsonPropertyName("certificate_number")]
    public string? NumeroCertificado { get; set; }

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
    int TipoCuentaId,
    string NumeroCuenta,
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

/// <summary>
/// Request que se envía a Affinity para registrar una propiedad
/// Endpoint Affinity: POST /api/sales/property
/// </summary>
public class AffinityPropiedadRequest
{
    [JsonPropertyName("identification_type")]
    [Required]
    public string IdentificationType { get; set; } = string.Empty;
    
    [JsonPropertyName("identification")]
    [Required]
    public string Identification { get; set; } = string.Empty;
    
    [JsonPropertyName("firstname")]
    [Required]
    public string Firstname { get; set; } = string.Empty;
    
    [JsonPropertyName("lastname")]
    [Required]
    public string Lastname { get; set; } = string.Empty;
    
    [JsonPropertyName("birthdate")]
    public string? Birthdate { get; set; }
    
    [JsonPropertyName("seller_id")]
    public int SellerId { get; set; }
    
    [JsonPropertyName("detail_plan_id")]
    public int DetailPlanId { get; set; }
    
    [JsonPropertyName("province_id")]
    public int ProvinceId { get; set; }
    
    [JsonPropertyName("city_id")]
    public int CityId { get; set; }
    
    [JsonPropertyName("account_type_id")]
    public int AccountTypeId { get; set; }
    
    [JsonPropertyName("account_number")]
    public string AccountNumber { get; set; } = string.Empty;
    
    [JsonPropertyName("account")]
    public AffinityAccountRequest? Account { get; set; }
    
    [JsonPropertyName("has_content_coverage")]
    public bool HasContentCoverage { get; set; }
    
    [JsonPropertyName("has_structure_coverage")]
    public bool HasStructureCoverage { get; set; }
    
    [JsonPropertyName("structure_id")]
    public int? StructureId { get; set; }
    
    [JsonPropertyName("business_name")]
    public string? BusinessName { get; set; }
    
    [JsonPropertyName("address")]
    public string Address { get; set; } = string.Empty;
    
    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;
    
    [JsonPropertyName("account_online_id")]
    public int? AccountOnlineId { get; set; }
    
    [JsonPropertyName("year_construction")]
    public string? YearConstruction { get; set; }
    
    [JsonPropertyName("floor_number")]
    public int? FloorNumber { get; set; }
    
    [JsonPropertyName("telephones")]
    public List<AffinityTelephoneRequest> Telephones { get; set; } = new();
    
    [JsonPropertyName("main_street")]
    public string? MainStreet { get; set; }
    
    [JsonPropertyName("numbering")]
    public string? Numbering { get; set; }
    
    [JsonPropertyName("sale_billing")]
    public AffinityBillingRequest? SaleBilling { get; set; }
    
    [JsonPropertyName("sale_subsidiary")]
    [Required]
    public List<AffinitySubsidiaryRequest> SaleSubsidiary { get; set; } = new();
}

public class AffinityAccountRequest
{
    [JsonPropertyName("account_type_id")]
    [Required]
    public int AccountTypeId { get; set; }
    
    [JsonPropertyName("account_number")]
    [Required]
    public string AccountNumber { get; set; } = string.Empty;
}

public class AffinityTelephoneRequest
{
    [JsonPropertyName("telephone_type_id")]
    public int TelephoneTypeId { get; set; }
    
    [JsonPropertyName("telephone")]
    public string Telephone { get; set; } = string.Empty;
    
    public AffinityTelephoneRequest() { }
    
    public AffinityTelephoneRequest(int telephoneTypeId, string telephone)
    {
        TelephoneTypeId = telephoneTypeId;
        Telephone = telephone;
    }
}

public class AffinityBillingRequest
{
    [JsonPropertyName("identification_type")]
    public string IdentificationType { get; set; } = string.Empty;
    
    [JsonPropertyName("identification")]
    public string Identification { get; set; } = string.Empty;
    
    [JsonPropertyName("firstname")]
    public string Firstname { get; set; } = string.Empty;
    
    [JsonPropertyName("lastname")]
    public string Lastname { get; set; } = string.Empty;
    
    [JsonPropertyName("city_id")]
    public int CityId { get; set; }
    
    [JsonPropertyName("address")]
    public string Address { get; set; } = string.Empty;
    
    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;
    
    [JsonPropertyName("province_phone_id")]
    public int? ProvincePhoneId { get; set; }
    
    [JsonPropertyName("phone")]
    public string Phone { get; set; } = string.Empty;
}

public class AffinitySubsidiaryRequest
{
    [JsonPropertyName("city_id")]
    public int CityId { get; set; }
    
    [JsonPropertyName("address")]
    public string Address { get; set; } = string.Empty;
    
    [JsonPropertyName("content_percentage")]
    public decimal? ContentPercentage { get; set; }
    
    [JsonPropertyName("structure_percentage")]
    public decimal? StructurePercentage { get; set; }
    
    [JsonPropertyName("main_street")]
    public string? MainStreet { get; set; }
    
    [JsonPropertyName("numbering")]
    public string? Numbering { get; set; }
    
    [JsonPropertyName("secondary_street")]
    public string? SecondaryStreet { get; set; }
    
    [JsonPropertyName("sector")]
    public string? Sector { get; set; }
    
    [JsonPropertyName("additional_information")]
    public string? AdditionalInformation { get; set; }
    
    [JsonPropertyName("structure_part_material")]
    public List<int>? StructurePartMaterial { get; set; }
}

/// <summary>
/// Response de Affinity para registro de propiedad
/// </summary>
public class RegistrarPropiedadResponse
{
    [JsonPropertyName("contract_id")]
    public long? ContratoId { get; set; }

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

