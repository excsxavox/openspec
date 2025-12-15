using System.Text.Json;
using System.Text.Json.Serialization;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

/// <summary>
/// Converter JSON que acepta tanto números como strings y los convierte a long
/// </summary>
public class LongOrStringConverter : JsonConverter<long>
{
    public override long Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        try
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.Number:
                    // Intentar obtener como diferentes tipos numéricos
                    if (reader.TryGetInt64(out var longValue))
                    {
                        return longValue;
                    }
                    if (reader.TryGetInt32(out var intValue))
                    {
                        return intValue;
                    }
                    if (reader.TryGetDouble(out var doubleValue))
                    {
                        return (long)doubleValue;
                    }
                    break;

                case JsonTokenType.String:
                    var stringValue = reader.GetString();
                    if (!string.IsNullOrWhiteSpace(stringValue) && long.TryParse(stringValue, out var parsedValue))
                    {
                        return parsedValue;
                    }
                    break;

                case JsonTokenType.Null:
                    return 0;
            }
        }
        catch
        {
            // Si falla cualquier conversión, retornar 0
        }

        return 0; // Default si falla la conversión
    }

    public override void Write(Utf8JsonWriter writer, long value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(value);
    }
}

/// <summary>
/// Converter JSON que acepta tanto números como strings y los convierte a int
/// </summary>
public class IntOrStringConverter : JsonConverter<int>
{
    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        try
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.Number:
                    if (reader.TryGetInt32(out var intValue))
                    {
                        return intValue;
                    }
                    if (reader.TryGetInt64(out var longValue))
                    {
                        return (int)longValue;
                    }
                    if (reader.TryGetDouble(out var doubleValue))
                    {
                        return (int)doubleValue;
                    }
                    break;

                case JsonTokenType.String:
                    var stringValue = reader.GetString();
                    if (!string.IsNullOrWhiteSpace(stringValue) && int.TryParse(stringValue, out var parsedValue))
                    {
                        return parsedValue;
                    }
                    break;

                case JsonTokenType.Null:
                    return 0;
            }
        }
        catch
        {
            // Si falla cualquier conversión, retornar 0
        }

        return 0; // Default si falla la conversión
    }

    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(value);
    }
}

/// <summary>
/// Entidad genérica para catálogos simples (id, name, code)
/// </summary>
public class CatalogoGenerico
{
    [JsonConverter(typeof(LongOrStringConverter))]
    public long Id { get; set; }
    
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
}

/// <summary>
/// Catálogo de provincias
/// </summary>
public class Provincia : CatalogoGenerico { }

/// <summary>
/// Catálogo de ciudades
/// </summary>
public class Ciudad : CatalogoGenerico
{
    [JsonConverter(typeof(LongOrStringConverter))]
    [JsonPropertyName("province_id")]
    public long ProvinciaId { get; set; }
}

/// <summary>
/// Catálogo de géneros
/// </summary>
public class Genero : CatalogoGenerico { }

/// <summary>
/// Catálogo de tipos de identificación
/// </summary>
public class TipoIdentificacion : CatalogoGenerico { }

/// <summary>
/// Catálogo de estructuras PYMES
/// </summary>
public class EstructuraPyme : CatalogoGenerico { }

/// <summary>
/// Catálogo de partes PYMES
/// </summary>
public class PartePyme : CatalogoGenerico { }

/// <summary>
/// Catálogo de materiales PYMES
/// </summary>
public class MaterialPyme : CatalogoGenerico { }

/// <summary>
/// Catálogo de aceptación PYMES
/// </summary>
public class AceptacionPyme
{
    [JsonPropertyName("structure_type")]
    public int StructureType { get; set; }
    
    [JsonPropertyName("part_type")]
    public int PartType { get; set; }
    
    [JsonPropertyName("material_type")]
    public int MaterialType { get; set; }
    
    [JsonPropertyName("accept")]
    public bool Accept { get; set; }
}

/// <summary>
/// Catálogo de tipos de cuenta
/// </summary>
public class TipoCuenta
{
    [JsonConverter(typeof(IntOrStringConverter))]
    [JsonPropertyName("account_type_category_id")]
    public int AccountTypeCategoryId { get; set; }
    
    [JsonPropertyName("account_type_category_name")]
    public string AccountTypeCategoryName { get; set; } = string.Empty;
    
    [JsonConverter(typeof(IntOrStringConverter))]
    [JsonPropertyName("account_type_id")]
    public int AccountTypeId { get; set; }
    
    [JsonPropertyName("account_type_name")]
    public string AccountTypeName { get; set; } = string.Empty;
    
    [JsonPropertyName("account_type_code")]
    public string AccountTypeCode { get; set; } = string.Empty;
}

/// <summary>
/// Catálogo de periodicidad de pago
/// </summary>
public class PeriodicidadPago
{
    [JsonConverter(typeof(IntOrStringConverter))]
    [JsonPropertyName("monthly_intervals")]
    public int MonthlyIntervals { get; set; }
    
    [JsonConverter(typeof(IntOrStringConverter))]
    [JsonPropertyName("annual_payments")]
    public int AnnualPayments { get; set; }
    
    [JsonConverter(typeof(IntOrStringConverter))]
    [JsonPropertyName("periodicity_id")]
    public int PeriodicityId { get; set; }
    
    [JsonPropertyName("periodicity_name")]
    public string PeriodicityName { get; set; } = string.Empty;
    
    [JsonPropertyName("periodicty_code")]
    public string PeriodictyCode { get; set; } = string.Empty;
}

/// <summary>
/// Plan de producto
/// </summary>
public class PlanProducto
{
    [JsonPropertyName("seller_online")]
    public bool SellerOnline { get; set; }
    
    [JsonPropertyName("product_id")]
    public int ProductId { get; set; }
    
    [JsonPropertyName("product_name")]
    public string ProductName { get; set; } = string.Empty;
    
    [JsonPropertyName("comercial_product_name")]
    public string ComercialProductName { get; set; } = string.Empty;
    
    [JsonPropertyName("product_code")]
    public string ProductCode { get; set; } = string.Empty;
    
    [JsonPropertyName("minimum_entry_age")]
    public int MinimumEntryAge { get; set; }
    
    [JsonPropertyName("maximum_entry_age")]
    public int MaximumEntryAge { get; set; }
    
    [JsonPropertyName("maximum_permanence_age")]
    public int MaximumPermanenceAge { get; set; }
    
    [JsonPropertyName("plan_id")]
    public int PlanId { get; set; }
    
    [JsonPropertyName("plan_name")]
    public string PlanName { get; set; } = string.Empty;
    
    [JsonPropertyName("plan_code")]
    public string PlanCode { get; set; } = string.Empty;
    
    [JsonPropertyName("digitize_file")]
    public bool DigitizeFile { get; set; }
    
    [JsonPropertyName("secure_content")]
    public bool SecureContent { get; set; }
    
    [JsonPropertyName("secure_structure")]
    public bool SecureStructure { get; set; }
    
    [JsonPropertyName("plan_product_type_id")]
    public int PlanProductTypeId { get; set; }
    
    [JsonPropertyName("type_name")]
    public string TypeName { get; set; } = string.Empty;
    
    [JsonPropertyName("plan_type_acronym")]
    public string PlanTypeAcronym { get; set; } = string.Empty;
    
    [JsonPropertyName("price")]
    public decimal Price { get; set; }
    
    [JsonConverter(typeof(IntOrStringConverter))]
    [JsonPropertyName("periodicity_id")]
    public int PeriodicityId { get; set; }
    
    [JsonPropertyName("periodicity")]
    public string Periodicity { get; set; } = string.Empty;
}

/// <summary>
/// Zonificación de empresa
/// </summary>
public class Zona
{
    [JsonPropertyName("id_zone")]
    public int IdZone { get; set; }
    
    [JsonPropertyName("parent_id")]
    public int ParentId { get; set; }
    
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
    
    [JsonPropertyName("code")]
    public int Code { get; set; }
    
    [JsonPropertyName("children")]
    public List<Zona> Children { get; set; } = new();
}

/// <summary>
/// Empresa/Compañía
/// </summary>
public class Empresa
{
    [JsonPropertyName("classification_id")]
    public int ClassificationId { get; set; }
    
    [JsonPropertyName("classification_company")]
    public string ClassificationCompany { get; set; } = string.Empty;
    
    [JsonPropertyName("type_company_id")]
    public int TypeCompanyId { get; set; }
    
    [JsonPropertyName("type_company")]
    public string TypeCompany { get; set; } = string.Empty;
    
    [JsonConverter(typeof(LongOrStringConverter))]
    [JsonPropertyName("company_id")]
    public long CompanyId { get; set; }
    
    [JsonPropertyName("company_name")]
    public string CompanyName { get; set; } = string.Empty;
    
    [JsonPropertyName("provider_type_id")]
    public int ProviderTypeId { get; set; }
    
    [JsonPropertyName("provider_type")]
    public string? ProviderType { get; set; }
    
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
}


