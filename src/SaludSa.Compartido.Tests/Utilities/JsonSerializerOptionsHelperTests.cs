using System.Text.Json;
using SaludSa.Compartido.Utilities;
using Xunit;

namespace SaludSa.Compartido.Tests.Utilities;

/// <summary>
/// Pruebas unitarias para <see cref="JsonSerializerOptionsHelper"/>.
/// </summary>
public class JsonSerializerOptionsHelperTests
{
    [Fact]
    public void CaseInsensitive_DeserializaYPermiteAccesoPorNombre()
    {
        var json = "{\"Nombre\":\"Test\",\"VALOR\":42}";
        var options = JsonSerializerOptionsHelper.CaseInsensitive;

        var doc = JsonSerializer.Deserialize<JsonElement>(json, options);
        Assert.True(doc.TryGetProperty("Nombre", out var n));
        Assert.Equal("Test", n.GetString());
        Assert.True(doc.TryGetProperty("VALOR", out var v));
        Assert.Equal(42, v.GetInt32());
    }

    [Fact]
    public void CaseInsensitive_NoEsNulo()
    {
        Assert.NotNull(JsonSerializerOptionsHelper.CaseInsensitive);
    }

    [Fact]
    public void CaseInsensitive_PropertyNameCaseInsensitiveEsTrue()
    {
        var options = JsonSerializerOptionsHelper.CaseInsensitive;
        Assert.True(options.PropertyNameCaseInsensitive);
    }
}
