using Moq;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.PlanesConPrecios;

/// <summary>
/// Pruebas unitarias para ObtenerPlanesConPreciosCasoDeUso (ramas de validación y cache).
/// </summary>
public class ObtenerPlanesConPreciosCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioCache> _mockCache;
    private readonly Mock<IServicioAffinityCliente> _mockAffinity;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerPlanesConPreciosCasoDeUso _casoDeUso;

    private const string EmpresasJsonActivo = @"[{""id"":9,""name"":""Sponsor"",""status"":""ACTIVO"",""classification_id"":4}]";

    /// <summary>
    /// Plan válido: activo, product_group_id 3, periodicidad MENSUAL, tipo cobertura contenido.
    /// Incluye campos mínimos para ProcesarYAgruparPlanes y CrearResultadoExitoso.
    /// </summary>
    private const string PlanesJsonUnPlan = @"[
        {
            ""plan_id"":101,
            ""product_id"":201,
            ""product_group_id"":3,
            ""product_group_name"":""Grupo Test"",
            ""plan_name"":""Plan Base"",
            ""plan_code"":""P001"",
            ""product_name"":""Producto A"",
            ""product_code"":""PRD001"",
            ""comercial_product_name"":""Producto Comercial A"",
            ""price"":25.50,
            ""periodicity_id"":1,
            ""periodicity_name"":""MENSUAL"",
            ""plan_product_type_name"":""PERSONA"",
            ""is_available_for_form"":true,
            ""is_content_covered"":true,
            ""is_structure_covered"":false
        }
    ]";

    /// <summary>
    /// Cache de grupos en formato esperado por ExtraerGruposDesdeJson (propiedad "grupos").
    /// </summary>
    private const string GruposProductoJson = @"{
        ""grupos"":[
            {
                ""id"":3,
                ""codigo"":""G3"",
                ""nombre"":""Grupo Test"",
                ""descripcion"":""Desc"",
                ""orden"":1,
                ""activo"":true,
                ""tipoCliente"":""NATURAL"",
                ""cantidadProductos"":1,
                ""metadata"":{""tipoProducto"":""PERSONA"",""requiereDigitalizacion"":false}
            }
        ]
    }";

    public ObtenerPlanesConPreciosCasoDeUsoPruebasUnitarias()
    {
        _mockCache = new Mock<IServicioCache>();
        _mockAffinity = new Mock<IServicioAffinityCliente>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ObtenerPlanesConPreciosCasoDeUso(_mockCache.Object, _mockAffinity.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_DeberiaInstanciarseCorrectamente()
    {
        Assert.NotNull(_casoDeUso);
    }

    [Fact]
    public async Task EjecutarAsync_ConSponsorNoValido_DeberiaRetornarError()
    {
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync("[]");
        var request = new ObtenerPlanesConPreciosRequest(IdSponsor: 99999, IdGruposProducto: new List<long> { 3 });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.NotNull(resultado.MensajeError);
        Assert.Contains("no existe", resultado.MensajeError, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConPlanesNoEnCache_DeberiaRetornarError()
    {
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmpresasJsonActivo);
        _mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("planes")), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        var request = new ObtenerPlanesConPreciosRequest(IdSponsor: 9, IdGruposProducto: new List<long> { 3 });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("No se encontraron planes", resultado.MensajeError);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionAlValidarSponsor_DeberiaRetornarErrorValidacion()
    {
        _mockCache.Setup(c => c.ObtenerRawAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de red"));
        var request = new ObtenerPlanesConPreciosRequest(IdSponsor: 9, IdGruposProducto: new List<long> { 3 });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("Error al validar sponsor", resultado.MensajeError);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("validar sponsor", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>()),
            Times.Once);
    }

    /// <summary>
    /// Flujo exitoso completo: sponsor válido, planes en cache, grupos en cache.
    /// Cubre ProcesarPlanesYValidar, ProcesarYAgruparPlanes, ConstruirResultadoExitosoAsync,
    /// CrearResultadoExitoso, DTOs de respuesta y ramas de periodicidad.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConDatosCompletosEnCache_DeberiaRetornarExitoConPlanesYGrupos()
    {
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmpresasJsonActivo);
        _mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("planes") && s.Contains("sponsor_id=9")), It.IsAny<CancellationToken>()))
            .ReturnsAsync(PlanesJsonUnPlan);
        _mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("grupos-producto") && s.Contains("sponsor_id=9")), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GruposProductoJson);

        var request = new ObtenerPlanesConPreciosRequest(IdSponsor: 9, IdGruposProducto: new List<long> { 3 });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Data);
        Assert.Equal(9, resultado.Data.IdSponsor);
        Assert.Equal("Sponsor", resultado.Data.NombreSponsor);
        Assert.NotEmpty(resultado.Data.GruposProducto);
        Assert.Single(resultado.Data.GruposProducto);
        Assert.Equal(3, resultado.Data.GruposProducto[0].Id);
        Assert.Equal("Grupo Test", resultado.Data.GruposProducto[0].Nombre);
        Assert.NotEmpty(resultado.Data.PlanesAgrupados);
        Assert.Contains("MENSUAL", resultado.Data.PeriodicidadesDisponibles);
        Assert.Equal(1, resultado.Data.TotalPlanesUnicos);
    }

    /// <summary>
    /// Sin grupos en cache, el caso de uso obtiene grupos desde planes (fallback).
    /// Cubre ObtenerGruposDesdePlanesAsync, ExtraerGruposDesdePlanes, CrearGrupoDesdePlan.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConPlanesEnCacheYSinGruposEnCache_DeberiaConstruirGruposDesdePlanes()
    {
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmpresasJsonActivo);
        _mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("planes") && s.Contains("sponsor_id=9")), It.IsAny<CancellationToken>()))
            .ReturnsAsync(PlanesJsonUnPlan);
        _mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("grupos-producto")), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        var request = new ObtenerPlanesConPreciosRequest(IdSponsor: 9, IdGruposProducto: new List<long> { 3 });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Data);
        Assert.NotEmpty(resultado.Data.GruposProducto);
        Assert.Equal(3, resultado.Data.GruposProducto[0].Id);
        Assert.NotEmpty(resultado.Data.PlanesAgrupados);
    }

    /// <summary>
    /// Planes en formato objeto con "datos" (ExtraerArrayDeJson).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConPlanesEnFormatoObjetoDatos_DeberiaProcesarCorrectamente()
    {
        var planesConDatos = $@"{{""datos"":{PlanesJsonUnPlan}}}";
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmpresasJsonActivo);
        _mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("planes") && s.Contains("sponsor_id=9")), It.IsAny<CancellationToken>()))
            .ReturnsAsync(planesConDatos);
        _mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("grupos-producto")), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GruposProductoJson);

        var request = new ObtenerPlanesConPreciosRequest(IdSponsor: 9, IdGruposProducto: new List<long> { 3 });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Data);
        Assert.NotEmpty(resultado.Data.PlanesAgrupados);
    }

    /// <summary>
    /// Sin IdGruposProducto ni TipoIdentificacion y planes sin product_group_id -> grupos vacíos.
    /// Cubre rama "Debe proporcionar al menos un grupo de productos".
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinGruposNiTipoIdentificacionYPlanesSinGrupo_DeberiaRetornarErrorGrupos()
    {
        var planesSinGrupo = @"[{""plan_id"":1,""product_id"":1,""is_available_for_form"":true}]";
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmpresasJsonActivo);
        _mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("planes") && s.Contains("sponsor_id=9")), It.IsAny<CancellationToken>()))
            .ReturnsAsync(planesSinGrupo);

        var request = new ObtenerPlanesConPreciosRequest(IdSponsor: 9, IdGruposProducto: null, TipoIdentificacion: null);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("al menos un grupo", resultado.MensajeError);
    }

    /// <summary>
    /// Plan con periodicidad ANUAL y tipo cobertura estructura.
    /// Cubre TienePeriodicidadAnual, DeterminarTipoCobertura (is_structure_covered).
    /// </summary>
    private const string PlanesJsonAnualEstructura = @"[
        {
            ""plan_id"":102,
            ""product_id"":202,
            ""product_group_id"":3,
            ""product_group_name"":""Grupo Test"",
            ""plan_name"":""Plan Anual"",
            ""plan_code"":""P002"",
            ""product_name"":""Producto B"",
            ""product_code"":""PRD002"",
            ""comercial_product_name"":""Producto B"",
            ""price"":200,
            ""periodicity_id"":2,
            ""periodicity_name"":""ANUAL"",
            ""plan_product_type_name"":""BIENES"",
            ""is_available_for_form"":true,
            ""is_content_covered"":false,
            ""is_structure_covered"":true
        }
    ]";

    /// <summary>
    /// Cache sin planes (null): se llama a Affinity, devuelve datos y se construye la respuesta.
    /// Cubre ObtenerPlanesDesdeAffinityAsync y GuardarPlanesEnCacheAsync.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConCacheSinPlanesYAffinityDevuelvePlanes_DeberiaUsarAffinityYExito()
    {
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmpresasJsonActivo);
        _mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("planes") && s.Contains("sponsor_id=9")), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        _mockAffinity.Setup(a => a.ObtenerCatalogoAsync("planes", It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(PlanesJsonUnPlan);
        _mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("grupos-producto")), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GruposProductoJson);

        var request = new ObtenerPlanesConPreciosRequest(IdSponsor: 9, IdGruposProducto: new List<long> { 3 });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Data);
        Assert.NotEmpty(resultado.Data.PlanesAgrupados);
        _mockAffinity.Verify(a => a.ObtenerCatalogoAsync("planes", It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConAffinityLanzaAlObtenerPlanes_DeberiaRegistrarErrorEnLog()
    {
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmpresasJsonActivo);
        _mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("planes") && s.Contains("sponsor_id=9")), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        _mockAffinity.Setup(a => a.ObtenerCatalogoAsync("planes", It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Affinity caído"));

        var request = new ObtenerPlanesConPreciosRequest(IdSponsor: 9, IdGruposProducto: new List<long> { 3 });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("No se encontraron planes", resultado.MensajeError, StringComparison.Ordinal);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("planes desde Affinity", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>()),
            Times.Once);
    }

    /// <summary>
    /// Plan con periodicidad ANUAL y cobertura estructura. Cubre ramas ANUAL y Estructura.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConPlanAnualYCoberturaEstructura_DeberiaIncluirPeriodicidadAnualYVarianteEstructura()
    {
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmpresasJsonActivo);
        _mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("planes") && s.Contains("sponsor_id=9")), It.IsAny<CancellationToken>()))
            .ReturnsAsync(PlanesJsonAnualEstructura);
        _mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("grupos-producto")), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GruposProductoJson);

        var request = new ObtenerPlanesConPreciosRequest(IdSponsor: 9, IdGruposProducto: new List<long> { 3 }, Periodicidad: "ANUAL");

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Data);
        Assert.Contains("ANUAL", resultado.Data.PeriodicidadesDisponibles);
        var planes = resultado.Data.PlanesAgrupados;
        Assert.Single(planes);
        var variantes = planes[0].Variantes.Estructura;
        Assert.NotNull(variantes);
        Assert.NotNull(variantes.Anual);
    }

    /// <summary>
    /// IdGruposProducto con id que no existe en los planes -> "No se encontraron planes que coincidan".
    /// Cubre rama planesAgrupados.Count == 0 en ProcesarPlanesYValidar.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConIdGrupoNoPresenteEnPlanes_DeberiaRetornarErrorSinCoincidencias()
    {
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmpresasJsonActivo);
        _mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("planes") && s.Contains("sponsor_id=9")), It.IsAny<CancellationToken>()))
            .ReturnsAsync(PlanesJsonUnPlan);
        _mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("grupos-producto")), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GruposProductoJson);

        var request = new ObtenerPlanesConPreciosRequest(IdSponsor: 9, IdGruposProducto: new List<long> { 999 });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("No se encontraron planes que coincidan", resultado.MensajeError);
    }

    /// <summary>
    /// TipoIdentificacion filtra planes por allowed_identification_types. Cubre ExtraerGruposDePlanesFiltrados.
    /// </summary>
    private const string PlanesJsonConTipoIdentificacion = @"[
        {
            ""plan_id"":103,
            ""product_id"":203,
            ""product_group_id"":5,
            ""product_group_name"":""Grupo 5"",
            ""plan_name"":""Plan Cédula"",
            ""plan_code"":""P003"",
            ""product_name"":""Producto C"",
            ""product_code"":""PRD003"",
            ""price"":50,
            ""periodicity_id"":1,
            ""periodicity_name"":""MENSUAL"",
            ""plan_product_type_name"":""PERSONA"",
            ""is_available_for_form"":true,
            ""allowed_identification_types"":""1,2"",
            ""is_content_covered"":true
        }
    ]";

    [Fact]
    public async Task EjecutarAsync_ConTipoIdentificacion_DeberiaFiltrarPlanesYDevolverGruposExtraidos()
    {
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmpresasJsonActivo);
        _mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("planes") && s.Contains("sponsor_id=9")), It.IsAny<CancellationToken>()))
            .ReturnsAsync(PlanesJsonConTipoIdentificacion);
        _mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("grupos-producto")), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        var request = new ObtenerPlanesConPreciosRequest(IdSponsor: 9, TipoIdentificacion: 1);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Data);
        Assert.Contains(5L, resultado.Data.IdGruposConsultados);
        Assert.NotEmpty(resultado.Data.PlanesAgrupados);
    }
}
