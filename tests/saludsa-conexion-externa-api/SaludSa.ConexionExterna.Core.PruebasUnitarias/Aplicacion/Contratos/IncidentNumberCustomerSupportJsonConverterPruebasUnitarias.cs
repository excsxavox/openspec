using System.Text.Json;
using System.Text.Json.Serialization;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.PruebasUnitarias.Aplicacion.Contratos;

/// <summary>
/// Cobertura de <see cref="IncidentNumberCustomerSupportJsonConverter"/>.
/// </summary>
public class IncidentNumberCustomerSupportJsonConverterPruebasUnitarias
{
    private sealed class Contenedor
    {
        [JsonPropertyName("incident_number")]
        [JsonConverter(typeof(IncidentNumberCustomerSupportJsonConverter))]
        public string IncidentNumber { get; set; } = string.Empty;
    }

    [Fact]
    public void Read_Cadena_DeberiaRetornarMismoTexto()
    {
        var json = """{"incident_number":"1077_1"}""";
        var r = JsonSerializer.Deserialize<Contenedor>(json);
        Assert.Equal("1077_1", r!.IncidentNumber);
    }

    [Fact]
    public void Read_NumeroEntero_DeberiaSerializarComoTexto()
    {
        var json = """{"incident_number":1077}""";
        var r = JsonSerializer.Deserialize<Contenedor>(json);
        Assert.Equal("1077", r!.IncidentNumber);
    }

    [Fact]
    public void Read_NumeroDouble_DeberiaUsarInvariantCulture()
    {
        var json = """{"incident_number":3.14}""";
        var r = JsonSerializer.Deserialize<Contenedor>(json);
        Assert.Equal("3.14", r!.IncidentNumber);
    }

    [Fact]
    public void Read_TokenNull_Directamente_DeberiaRetornarVacio()
    {
        var conv = new IncidentNumberCustomerSupportJsonConverter();
        var reader = new Utf8JsonReader("null"u8);
        reader.Read();
        var r = conv.Read(ref reader, typeof(string), new JsonSerializerOptions());
        Assert.Equal(string.Empty, r);
    }

    [Fact]
    public void Read_TokenNoSoportado_DeberiaLanzarJsonException()
    {
        var json = """{"incident_number":true}""";
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Contenedor>(json));
    }

    [Fact]
    public void Write_ValorYNull_DeberiaEmitirString()
    {
        var conv = new IncidentNumberCustomerSupportJsonConverter();
        var opt = new JsonSerializerOptions();
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            conv.Write(w, "abc", opt);
        }

        Assert.Contains("\"abc\"", System.Text.Encoding.UTF8.GetString(ms.ToArray()));

        ms.SetLength(0);
        using (var w2 = new Utf8JsonWriter(ms))
        {
            conv.Write(w2, null!, opt);
        }

        Assert.Contains("\"\"", System.Text.Encoding.UTF8.GetString(ms.ToArray()));
    }

    [Fact]
    public void IncidenteCustomerSupportDto_DeserializaIncidentNumberNumerico_CubreAffinityContratos()
    {
        const string json =
            """{"company_id":8,"company_name":"Cia","plan_id":1,"plan_name":"Plan","titule":"Inc","status":"Abierto","notification_date":"2024-01-01","incident_date":"2024-01-02","incident_number":999,"observation":"obs","operator":"op","entry_date":"2024-01-03"}""";
        var dto = JsonSerializer.Deserialize<IncidenteCustomerSupportDto>(json);
        Assert.NotNull(dto);
        Assert.Equal("999", dto.IncidentNumber);
        Assert.Equal("Inc", dto.Title);
    }
}
