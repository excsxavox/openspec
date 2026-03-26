using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace SaludSa.Compartido.Aplicacion.DTOs;

#region Affinity Persona Request

/// <summary>
/// Request que se envía a Affinity para registrar una persona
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
    public List<AffinityPhoneRequest> Phones { get; set; } = new();
    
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
    public AffinityHolderRequest? Holder { get; set; }
}

public class AffinityPhoneRequest
{
    [JsonPropertyName("acronym")]
    public string Acronym { get; set; } = string.Empty;
    
    [JsonPropertyName("phone_number")]
    public string PhoneNumber { get; set; } = string.Empty;
    
    public AffinityPhoneRequest() { }
    
    public AffinityPhoneRequest(string acronym, string phoneNumber)
    {
        Acronym = acronym;
        PhoneNumber = phoneNumber;
    }
}

public class AffinityHolderRequest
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
    public List<AffinityPhoneRequest> Phones { get; set; } = new();
    
    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;
}

#endregion

#region Affinity Propiedad Request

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
    
    [JsonPropertyName("legal_representative")]
    public AffinityLegalRepresentativeRequest? LegalRepresentative { get; set; }
    
    [JsonPropertyName("sale_billing")]
    public AffinityBillingRequest? SaleBilling { get; set; }
    
    [JsonPropertyName("sale_subsidiary")]
    [Required]
    public List<AffinitySubsidiaryRequest> SaleSubsidiary { get; set; } = new();
    
    [JsonPropertyName("business_turn_code")]
    public string? BusinessTurnCode { get; set; }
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

public class AffinityLegalRepresentativeRequest
{
    [JsonPropertyName("identification")]
    public string Identification { get; set; } = string.Empty;
    
    [JsonPropertyName("firstname")]
    public string Firstname { get; set; } = string.Empty;
    
    [JsonPropertyName("lastname")]
    public string Lastname { get; set; } = string.Empty;
    
    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;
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

#endregion
