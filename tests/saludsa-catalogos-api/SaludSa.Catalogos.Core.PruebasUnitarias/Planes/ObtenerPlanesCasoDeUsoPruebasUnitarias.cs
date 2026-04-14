using AutoMapper;
using Moq;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;
using System.Text.Json;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.Planes;

/// <summary>
/// Pruebas unitarias para ObtenerPlanesCasoDeUso.
/// </summary>
public class ObtenerPlanesCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioCache> _mockCache;
    private readonly Mock<IMapper> _mockMapper;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerPlanesCasoDeUso _casoDeUso;

    private const string EmpresasJsonActivo = @"[
        { ""id"": 9, ""name"": ""Sponsor Test"", ""status"": ""ACTIVO"", ""classification_id"": 4 }
    ]";

    public ObtenerPlanesCasoDeUsoPruebasUnitarias()
    {
        _mockCache = new Mock<IServicioCache>();
        _mockMapper = new Mock<IMapper>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ObtenerPlanesCasoDeUso(_mockCache.Object, _mockMapper.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_DeberiaInstanciarseCorrectamente()
    {
        Assert.NotNull(_casoDeUso);
    }

    [Fact]
    public async Task EjecutarAsync_ConSponsorNoEncontrado_DeberiaRetornarError()
    {
        var request = new ObtenerPlanesRequest(idSponsor: 99999, idProductos: new List<long> { 16 });
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync("[]");

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("no existe", resultado.MensajeError, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConEmpresasNoDisponibles_DeberiaRetornarError()
    {
        var request = new ObtenerPlanesRequest(idSponsor: 9, idProductos: new List<long> { 16 });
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
        var request = new ObtenerPlanesRequest(idSponsor: 9, idProductos: new List<long> { 16 });
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmpresasJsonActivo);
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:planes:sponsor_id=9", It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("No se encontraron planes", resultado.MensajeError, StringComparison.OrdinalIgnoreCase);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("planes", StringComparison.OrdinalIgnoreCase) && m.Contains("caché", StringComparison.OrdinalIgnoreCase)),
                It.Is<Dictionary<string, string>>(d => d["IdSponsor"] == "9")),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConSponsorActivoYPlanesQueCoinciden_DeberiaRetornarExito()
    {
        var request = new ObtenerPlanesRequest(idSponsor: 9, idProductos: new List<long> { 16 });
        var planesJson = @"[
            {
                ""product_id"": 16,
                ""plan_id"": 26,
                ""plan_name"": ""Plan Test"",
                ""product_name"": ""Producto"",
                ""product_group_id"": 3,
                ""product_group_name"": ""Grupo"",
                ""is_available_for_form"": true,
                ""plan_product_type_code"": ""P""
            }
        ]";
        var planDto = new PlanDto(
            Id: 26,
            Nombre: "Plan Test",
            Orden: 1,
            ProductoId: 16,
            NombreProducto: "Producto",
            GrupoProductoId: 3,
            NombreGrupoProducto: "Grupo",
            NombrePersonalizado: null,
            Disponible: true,
            PrecioBase: null,
            Descripcion: null,
            TipoCliente: "NATURAL",
            Metadata: null
        );

        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmpresasJsonActivo);
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:planes:sponsor_id=9", It.IsAny<CancellationToken>()))
            .ReturnsAsync(planesJson);
        _mockMapper.Setup(m => m.Map<PlanDto>(It.IsAny<JsonElement>())).Returns(planDto);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Data);
        Assert.Equal(9, resultado.Data.idSponsor);
        Assert.Single(resultado.Data.Planes);
        Assert.Equal(26, resultado.Data.Planes[0].Id);
        Assert.Equal("Plan Test", resultado.Data.Planes[0].Nombre);
        _mockLogger.Verify(
            l => l.Info(
                It.Is<string>(m => m.Contains("Se encontraron planes", StringComparison.OrdinalIgnoreCase)),
                It.Is<Dictionary<string, string>>(d =>
                    d["IdSponsor"] == "9" && d["CantidadPlanes"] == "1")),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConPlanNoEnIdProductos_DeberiaRetornarSinResultados()
    {
        var request = new ObtenerPlanesRequest(idSponsor: 9, idProductos: new List<long> { 99 });
        var planesJson = @"[
            {
                ""product_id"": 16,
                ""plan_id"": 26,
                ""plan_name"": ""Plan Otro"",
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
    public async Task EjecutarAsync_ConPlanInactivoYSoloActivos_DeberiaExcluirPlan()
    {
        var request = new ObtenerPlanesRequest(idSponsor: 9, idProductos: new List<long> { 16 }, SoloActivos: true);
        var planesJson = @"[
            {
                ""product_id"": 16,
                ""plan_id"": 26,
                ""plan_name"": ""Plan Inactivo"",
                ""is_available_for_form"": false,
                ""product_group_id"": 3,
                ""product_group_name"": ""Grupo""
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
    public async Task EjecutarAsync_ConSponsorInactivo_DeberiaRetornarError()
    {
        var request = new ObtenerPlanesRequest(idSponsor: 9, idProductos: new List<long> { 16 });
        var empresasInactivo = @"[{ ""id"": 9, ""name"": ""Inactivo"", ""status"": ""INACTIVO"", ""classification_id"": 4 }]";
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasInactivo);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("no está activo", resultado.MensajeError, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionAlValidarSponsor_DeberiaRetornarErrorValidacion()
    {
        var request = new ObtenerPlanesRequest(idSponsor: 9, idProductos: new List<long> { 16 });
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
        var request = new ObtenerPlanesRequest(idSponsor: 9, idProductos: new List<long> { 16 });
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
                It.Is<string>(m => m.Contains("obtener planes", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d => d["IdSponsor"] == "9")),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConFormatoPlanesNoArray_DeberiaRetornarError()
    {
        var request = new ObtenerPlanesRequest(idSponsor: 9, idProductos: new List<long> { 16 });
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmpresasJsonActivo);
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:planes:sponsor_id=9", It.IsAny<CancellationToken>()))
            .ReturnsAsync(@"{}");

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("filtrar planes", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
        _mockLogger.Verify(
            l => l.Info(
                It.Is<string>(m => m.Contains("Se encontraron planes", StringComparison.OrdinalIgnoreCase)),
                It.Is<Dictionary<string, string>>(d => d["CantidadPlanes"] == "0" && d["IdSponsor"] == "9")),
            Times.Once);
    }
}
