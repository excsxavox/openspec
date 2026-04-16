using AutoMapper;
using Moq;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;
using System.Text.Json;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.Productos;

/// <summary>
/// Pruebas unitarias para ObtenerProductosCasoDeUso.
/// </summary>
public class ObtenerProductosCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioCache> _mockCache;
    private readonly Mock<IMapper> _mockMapper;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerProductosCasoDeUso _casoDeUso;

    private const string EmpresasJsonActivo = @"[
        { ""id"": 9, ""name"": ""Sponsor Test"", ""status"": ""ACTIVO"", ""classification_id"": 4 }
    ]";

    public ObtenerProductosCasoDeUsoPruebasUnitarias()
    {
        _mockCache = new Mock<IServicioCache>();
        _mockMapper = new Mock<IMapper>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ObtenerProductosCasoDeUso(_mockCache.Object, _mockMapper.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_DeberiaInstanciarseCorrectamente()
    {
        Assert.NotNull(_casoDeUso);
    }

    [Fact]
    public async Task EjecutarAsync_ConSponsorNoEncontrado_DeberiaRetornarError()
    {
        var request = new ObtenerProductosRequest(idSponsor: 99999, idGruposProducto: new List<long> { 3 });
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync("[]");

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("no existe", resultado.MensajeError, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConEmpresasNoDisponibles_DeberiaRetornarError()
    {
        var request = new ObtenerProductosRequest(idSponsor: 9, idGruposProducto: new List<long> { 3 });
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("temporalmente no disponible", resultado.MensajeError, StringComparison.OrdinalIgnoreCase);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("empresas", StringComparison.OrdinalIgnoreCase) && m.Contains("caché", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConPlanesNoEnCache_DeberiaRetornarError()
    {
        var request = new ObtenerProductosRequest(idSponsor: 9, idGruposProducto: new List<long> { 3 });
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmpresasJsonActivo);
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:planes:sponsor_id=9", It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("No se encontraron planes", resultado.MensajeError);
    }

    [Fact]
    public async Task EjecutarAsync_ConSponsorActivoYProductosQueCoinciden_DeberiaRetornarExito()
    {
        var request = new ObtenerProductosRequest(idSponsor: 9, idGruposProducto: new List<long> { 3 });
        var planesJson = @"[
            {
                ""product_id"": 16,
                ""product_name"": ""Producto Test"",
                ""product_group_id"": 3,
                ""product_group_name"": ""Grupo"",
                ""is_available_for_form"": true,
                ""plan_product_type_code"": ""P""
            }
        ]";
        var productoDto = new ProductoDto(
            Id: 16,
            Nombre: "Producto Test",
            Orden: 1,
            GrupoProductoId: 3,
            NombreGrupo: "Grupo",
            NombrePersonalizado: null,
            Disponible: true,
            Metadata: null
        );

        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmpresasJsonActivo);
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:planes:sponsor_id=9", It.IsAny<CancellationToken>()))
            .ReturnsAsync(planesJson);
        _mockMapper.Setup(m => m.Map<ProductoDto>(It.IsAny<JsonElement>())).Returns(productoDto);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Data);
        Assert.Equal(9, resultado.Data.idSponsor);
        Assert.Single(resultado.Data.Productos);
        Assert.Equal(16, resultado.Data.Productos[0].Id);
        Assert.Equal("Producto Test", resultado.Data.Productos[0].Nombre);
    }

    [Fact]
    public async Task EjecutarAsync_ConGrupoNoEnIdGruposProducto_DeberiaRetornarSinResultados()
    {
        var request = new ObtenerProductosRequest(idSponsor: 9, idGruposProducto: new List<long> { 99 });
        var planesJson = @"[
            {
                ""product_id"": 16,
                ""product_name"": ""Producto"",
                ""product_group_id"": 3,
                ""product_group_name"": ""Grupo"",
                ""is_available_for_form"": true
            }
        ]";

        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmpresasJsonActivo);
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:planes:sponsor_id=9", It.IsAny<CancellationToken>()))
            .ReturnsAsync(planesJson);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("No se encontraron resultados", resultado.MensajeError);
    }

    [Fact]
    public async Task EjecutarAsync_ConPlanInactivoYSoloActivos_DeberiaExcluirProducto()
    {
        var request = new ObtenerProductosRequest(idSponsor: 9, idGruposProducto: new List<long> { 3 }, SoloActivos: true);
        var planesJson = @"[
            {
                ""product_id"": 16,
                ""product_name"": ""Inactivo"",
                ""product_group_id"": 3,
                ""is_available_for_form"": false
            }
        ]";

        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmpresasJsonActivo);
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:planes:sponsor_id=9", It.IsAny<CancellationToken>()))
            .ReturnsAsync(planesJson);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("No se encontraron resultados", resultado.MensajeError);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionAlValidarSponsor_DeberiaRetornarErrorValidacion()
    {
        var request = new ObtenerProductosRequest(idSponsor: 9, idGruposProducto: new List<long> { 3 });
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de red"));

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("Error al validar sponsor", resultado.MensajeError);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("validar sponsor", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d => d["SponsorId"] == "9")),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionAlObtenerPlanes_DeberiaRetornarErrorInterno()
    {
        var request = new ObtenerProductosRequest(idSponsor: 9, idGruposProducto: new List<long> { 3 });
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmpresasJsonActivo);
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:planes:sponsor_id=9", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de red"));

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("Error interno", resultado.MensajeError);
        Assert.NotNull(resultado.Errores);
        Assert.Contains("Error de red", resultado.Errores[0]);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("obtener productos", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d => d["IdSponsor"] == "9")),
            Times.Once);
    }
}
