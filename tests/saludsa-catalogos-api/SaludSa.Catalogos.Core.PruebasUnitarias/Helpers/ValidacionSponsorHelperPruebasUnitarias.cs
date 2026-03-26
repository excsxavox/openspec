using Moq;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Helpers;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using System.Text.Json;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.Helpers;

/// <summary>
/// Pruebas unitarias para ValidacionSponsorHelper (métodos estáticos de validación de sponsor y planes).
/// </summary>
public class ValidacionSponsorHelperPruebasUnitarias
{
    private readonly Mock<IServicioCache> _mockCache;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ValidacionSponsorHelperPruebasUnitarias()
    {
        _mockCache = new Mock<IServicioCache>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    #region ObtenerValorLong

    [Fact]
    public void ObtenerValorLong_ConNumeroInt64_DeberiaRetornarValor()
    {
        var elemento = JsonSerializer.Deserialize<JsonElement>("42");
        var resultado = ValidacionSponsorHelper.ObtenerValorLong(elemento);
        Assert.Equal(42L, resultado);
    }

    [Fact]
    public void ObtenerValorLong_ConNumeroDouble_DeberiaTruncarALong()
    {
        var elemento = JsonSerializer.Deserialize<JsonElement>("99.9");
        var resultado = ValidacionSponsorHelper.ObtenerValorLong(elemento);
        Assert.Equal(99L, resultado);
    }

    [Fact]
    public void ObtenerValorLong_ConString_DeberiaRetornarNull()
    {
        var elemento = JsonSerializer.Deserialize<JsonElement>("\"42\"");
        var resultado = ValidacionSponsorHelper.ObtenerValorLong(elemento);
        Assert.Null(resultado);
    }

    [Fact]
    public void ObtenerValorLong_ConNull_DeberiaRetornarNull()
    {
        var elemento = JsonSerializer.Deserialize<JsonElement>("null");
        var resultado = ValidacionSponsorHelper.ObtenerValorLong(elemento);
        Assert.Null(resultado);
    }

    #endregion

    #region EsPlanActivo

    [Fact]
    public void EsPlanActivo_ConIsAvailableForFormTrue_DeberiaRetornarTrue()
    {
        var plan = JsonSerializer.Deserialize<JsonElement>(@"{ ""is_available_for_form"": true }");
        Assert.True(ValidacionSponsorHelper.EsPlanActivo(plan));
    }

    [Fact]
    public void EsPlanActivo_ConIsAvailableForFormFalse_DeberiaRetornarFalse()
    {
        var plan = JsonSerializer.Deserialize<JsonElement>(@"{ ""is_available_for_form"": false }");
        Assert.False(ValidacionSponsorHelper.EsPlanActivo(plan));
    }

    [Fact]
    public void EsPlanActivo_ConIsAvailableForFormStringTrue_DeberiaRetornarTrue()
    {
        var plan = JsonSerializer.Deserialize<JsonElement>(@"{ ""is_available_for_form"": ""true"" }");
        Assert.True(ValidacionSponsorHelper.EsPlanActivo(plan));
    }

    [Fact]
    public void EsPlanActivo_SinCampo_DeberiaRetornarFalse()
    {
        var plan = JsonSerializer.Deserialize<JsonElement>(@"{ ""plan_id"": 1 }");
        Assert.False(ValidacionSponsorHelper.EsPlanActivo(plan));
    }

    #endregion

    #region BuscarEmpresaPorId

    [Fact]
    public void BuscarEmpresaPorId_ConIdExistente_DeberiaRetornarEmpresa()
    {
        var array = JsonSerializer.Deserialize<JsonElement>(@"[{ ""id"": 1, ""name"": ""A"" }, { ""id"": 9, ""name"": ""B"" }]");
        var resultado = ValidacionSponsorHelper.BuscarEmpresaPorId(array, 9);
        Assert.True(resultado.HasValue);
        Assert.Equal(9L, resultado!.Value.GetProperty("id").GetInt64());
        Assert.Equal("B", resultado.Value.GetProperty("name").GetString());
    }

    [Fact]
    public void BuscarEmpresaPorId_ConIdNoExistente_DeberiaRetornarNull()
    {
        var array = JsonSerializer.Deserialize<JsonElement>(@"[{ ""id"": 1 }, { ""id"": 2 }]");
        var resultado = ValidacionSponsorHelper.BuscarEmpresaPorId(array, 99);
        Assert.False(resultado.HasValue);
    }

    [Fact]
    public void BuscarEmpresaPorId_ConElementoSinId_DeberiaIgnorarYContinuar()
    {
        var array = JsonSerializer.Deserialize<JsonElement>(@"[{ ""name"": ""SinId"" }, { ""id"": 5, ""name"": ""ConId"" }]");
        var resultado = ValidacionSponsorHelper.BuscarEmpresaPorId(array, 5);
        Assert.True(resultado.HasValue);
        Assert.Equal(5L, resultado!.Value.GetProperty("id").GetInt64());
    }

    #endregion

    #region ObtenerNombreEmpresa

    [Fact]
    public void ObtenerNombreEmpresa_ConNombre_DeberiaRetornarNombre()
    {
        var empresa = JsonSerializer.Deserialize<JsonElement>(@"{ ""id"": 1, ""name"": ""Empresa Test"" }");
        var resultado = ValidacionSponsorHelper.ObtenerNombreEmpresa(empresa);
        Assert.Equal("Empresa Test", resultado);
    }

    [Fact]
    public void ObtenerNombreEmpresa_SinNombre_DeberiaRetornarNull()
    {
        var empresa = JsonSerializer.Deserialize<JsonElement>(@"{ ""id"": 1 }");
        var resultado = ValidacionSponsorHelper.ObtenerNombreEmpresa(empresa);
        Assert.Null(resultado);
    }

    #endregion

    #region ValidarEstadoYClasificacionSponsor

    [Fact]
    public void ValidarEstadoYClasificacionSponsor_ConStatusInactivo_DeberiaRetornarMensajeError()
    {
        var empresa = JsonSerializer.Deserialize<JsonElement>(@"{ ""id"": 9, ""status"": ""INACTIVO"", ""classification_id"": 4 }");
        var resultado = ValidacionSponsorHelper.ValidarEstadoYClasificacionSponsor(empresa, 9);
        Assert.NotNull(resultado);
        Assert.Contains("no está activo", resultado, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidarEstadoYClasificacionSponsor_ConClassificationIdNoSponsor_DeberiaRetornarMensajeError()
    {
        var empresa = JsonSerializer.Deserialize<JsonElement>(@"{ ""id"": 9, ""status"": ""ACTIVO"", ""classification_id"": 1 }");
        var resultado = ValidacionSponsorHelper.ValidarEstadoYClasificacionSponsor(empresa, 9);
        Assert.NotNull(resultado);
        Assert.Contains("no es un sponsor válido", resultado, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidarEstadoYClasificacionSponsor_ConSponsorActivoYClasificacion4_DeberiaRetornarNull()
    {
        var empresa = JsonSerializer.Deserialize<JsonElement>(@"{ ""id"": 9, ""status"": ""ACTIVO"", ""classification_id"": 4 }");
        var resultado = ValidacionSponsorHelper.ValidarEstadoYClasificacionSponsor(empresa, 9);
        Assert.Null(resultado);
    }

    [Fact]
    public void ValidarEstadoYClasificacionSponsor_SinStatus_DeberiaConsiderarValido()
    {
        var empresa = JsonSerializer.Deserialize<JsonElement>(@"{ ""id"": 9, ""classification_id"": 4 }");
        var resultado = ValidacionSponsorHelper.ValidarEstadoYClasificacionSponsor(empresa, 9);
        Assert.Null(resultado);
    }

    #endregion

    #region ObtenerEmpresasDesdeCacheAsync

    [Fact]
    public async Task ObtenerEmpresasDesdeCacheAsync_ConDatosEnCache_DeberiaRetornarJsonElement()
    {
        var json = @"[{ ""id"": 9, ""name"": ""Sponsor"" }]";
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(json);

        var resultado = await ValidacionSponsorHelper.ObtenerEmpresasDesdeCacheAsync(
            _mockCache.Object, _mockLogger.Object, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(JsonValueKind.Array, resultado!.Value.ValueKind);
        Assert.Equal(1, resultado.Value.GetArrayLength());
    }

    [Fact]
    public async Task ObtenerEmpresasDesdeCacheAsync_ConCacheVacio_DeberiaRetornarNull()
    {
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        var resultado = await ValidacionSponsorHelper.ObtenerEmpresasDesdeCacheAsync(
            _mockCache.Object, _mockLogger.Object, CancellationToken.None);

        Assert.Null(resultado);
        _mockLogger.Verify(l => l.Warning(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()), Times.Once);
    }

    #endregion

    #region ValidarSponsorAsync

    [Fact]
    public async Task ValidarSponsorAsync_ConSponsorActivo_DeberiaRetornarValido()
    {
        var empresasJson = @"[{ ""id"": 9, ""name"": ""Sponsor Test"", ""status"": ""ACTIVO"", ""classification_id"": 4 }]";
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasJson);

        var (esValido, mensaje, nombreSponsor) = await ValidacionSponsorHelper.ValidarSponsorAsync(
            9, _mockCache.Object, _mockLogger.Object, CancellationToken.None);

        Assert.True(esValido);
        Assert.Equal("Sponsor válido", mensaje);
        Assert.Equal("Sponsor Test", nombreSponsor);
    }

    [Fact]
    public async Task ValidarSponsorAsync_ConCacheNull_DeberiaRetornarNoValido()
    {
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        var (esValido, mensaje, _) = await ValidacionSponsorHelper.ValidarSponsorAsync(
            9, _mockCache.Object, _mockLogger.Object, CancellationToken.None);

        Assert.False(esValido);
        Assert.Contains("temporalmente no disponible", mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ValidarSponsorAsync_ConSponsorNoEnLista_DeberiaRetornarNoExiste()
    {
        var empresasJson = @"[{ ""id"": 1, ""name"": ""Otro"", ""status"": ""ACTIVO"", ""classification_id"": 4 }]";
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasJson);

        var (esValido, mensaje, _) = await ValidacionSponsorHelper.ValidarSponsorAsync(
            99999, _mockCache.Object, _mockLogger.Object, CancellationToken.None);

        Assert.False(esValido);
        Assert.Contains("no existe", mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ValidarSponsorAsync_ConSponsorInactivo_DeberiaRetornarNoActivo()
    {
        var empresasJson = @"[{ ""id"": 9, ""name"": ""Inactivo"", ""status"": ""INACTIVO"", ""classification_id"": 4 }]";
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasJson);

        var (esValido, mensaje, _) = await ValidacionSponsorHelper.ValidarSponsorAsync(
            9, _mockCache.Object, _mockLogger.Object, CancellationToken.None);

        Assert.False(esValido);
        Assert.Contains("no está activo", mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ValidarSponsorAsync_ConEmpresaNoSponsor_DeberiaRetornarNoSponsorValido()
    {
        var empresasJson = @"[{ ""id"": 9, ""name"": ""Empresa"", ""status"": ""ACTIVO"", ""classification_id"": 1 }]";
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasJson);

        var (esValido, mensaje, _) = await ValidacionSponsorHelper.ValidarSponsorAsync(
            9, _mockCache.Object, _mockLogger.Object, CancellationToken.None);

        Assert.False(esValido);
        Assert.Contains("no es un sponsor válido", mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ValidarSponsorAsync_ConExcepcionEnCache_DeberiaRetornarErrorYLoggear()
    {
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Cache falló"));

        var (esValido, mensaje, _) = await ValidacionSponsorHelper.ValidarSponsorAsync(
            9, _mockCache.Object, _mockLogger.Object, CancellationToken.None);

        Assert.False(esValido);
        Assert.Equal("Error al validar sponsor", mensaje);
        _mockLogger.Verify(l => l.Error(It.IsAny<string>(), It.IsAny<Exception>(), It.IsAny<Dictionary<string, string>>()), Times.Once);
    }

    #endregion
}
