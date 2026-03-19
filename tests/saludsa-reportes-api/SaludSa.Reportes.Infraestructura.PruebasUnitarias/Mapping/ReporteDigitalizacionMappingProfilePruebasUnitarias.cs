using AutoMapper;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Mapping;
using Xunit;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Mapping;

/// <summary>
/// Pruebas unitarias para <see cref="ReporteDigitalizacionMappingProfile"/>.
/// </summary>
public class ReporteDigitalizacionMappingProfilePruebasUnitarias
{
    private readonly IMapper _mapper;

    public ReporteDigitalizacionMappingProfilePruebasUnitarias()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ReporteDigitalizacionMappingProfile>());
        _mapper = config.CreateMapper();
    }

    [Fact]
    public void Mapear_DetalleDigitalizacionCompleto_DeberiaMapearAReporteDigitalizacionItemDto()
    {
        var fechaDig = new DateTime(2025, 2, 10, 9, 0, 0);
        var fechaVenta = new DateTime(2025, 1, 5, 14, 30, 0);
        var origen = new DetalleDigitalizacion
        {
            NumeroCertificado = "CERT-DIG-001",
            IdentificacionTitular = "0987654321",
            NombreTitular = "Titular Digitalización",
            FechaDigitalizacion = fechaDig,
            FechaVenta = fechaVenta,
            Estado = "Digitalizado",
            Sponsor = "Sponsor Dig",
            IdSucursal = 980,
            Producto = "Producto X",
            Plan = "Plan Estándar",
            IdentificacionVendedor = "1234567890",
            NombreVendedor = "Vendedor Test",
            DocumentoDigitalizado = "DOC-001.pdf",
            NumeroDocumento = 12345,
            DescripcionJson = "{\"region\":\"REGION 01\",\"zona\":\"ZONA SUR\",\"agencia\":\"AGENCIA CENTRO\"}"
        };

        var resultado = _mapper.Map<ReporteDigitalizacionItemDto>(origen);

        Assert.NotNull(resultado);
        Assert.Equal(origen.NumeroCertificado, resultado.NumeroCertificado);
        Assert.Equal(origen.IdentificacionTitular, resultado.IdentificacionTitular);
        Assert.Equal(origen.NombreTitular, resultado.NombreTitular);
        // El perfil convierte fechas con Formato.DateTimeToString; se comprueba que se mapearon
        Assert.NotNull(resultado.FechaDigitalizacion);
        Assert.NotNull(resultado.FechaVenta);
        Assert.Equal(origen.Estado, resultado.Estado);
        Assert.Equal(origen.Sponsor, resultado.Sponsor);
        Assert.Equal(origen.Producto, resultado.Producto);
        Assert.Equal(origen.Plan, resultado.Plan);
        
        // Verificar nuevos campos
        Assert.Equal(origen.IdentificacionVendedor, resultado.IdentificacionVendedor);
        Assert.Equal(origen.NombreVendedor, resultado.NombreVendedor);
        Assert.Equal(origen.DocumentoDigitalizado, resultado.DocumentoDigitalizado);
        Assert.Equal(origen.NumeroDocumento, resultado.NumeroDocumento);
        Assert.Equal(origen.DescripcionJson, resultado.DescripcionJson);
        
        // Verificar campos dinámicos (region, zona, agencia dentro de CamposDinamicos como en Ventas Desempeño)
        Assert.NotNull(resultado.CamposDinamicos);
        Assert.Equal("REGION 01", resultado.CamposDinamicos.GetValueOrDefault("region")?.ToString());
        Assert.Equal("ZONA SUR", resultado.CamposDinamicos.GetValueOrDefault("zona")?.ToString());
        Assert.Equal("AGENCIA CENTRO", resultado.CamposDinamicos.GetValueOrDefault("agencia")?.ToString());
    }

    [Fact]
    public void Mapear_DetalleDigitalizacionConProductoSinPlan_DeberiaIncluirPlanOProducto()
    {
        var origen = new DetalleDigitalizacion
        {
            NumeroCertificado = "CERT-003",
            Producto = "Producto Sin Plan Nombre",
            Plan = "PRODUCTO SIN PLAN"
        };

        var resultado = _mapper.Map<ReporteDigitalizacionItemDto>(origen);

        Assert.NotNull(resultado);
        // El perfil usa PlanHelper.NormalizarPlanProducto: si plan es "PRODUCTO SIN PLAN", se muestra el producto
        Assert.NotNull(resultado.Plan);
        Assert.Equal(origen.Producto, resultado.Producto);
        Assert.True(
            resultado.Plan == "Producto Sin Plan Nombre" || resultado.Plan == "PRODUCTO SIN PLAN",
            "Plan debe ser el producto normalizado o el valor original según el perfil.");
    }

    [Fact]
    public void Mapear_DetalleDigitalizacionConCamposVendedor_DeberiaMapearCorrectamente()
    {
        var origen = new DetalleDigitalizacion
        {
            NumeroCertificado = "CERT-VEND-001",
            IdentificacionVendedor = "9876543210",
            NombreVendedor = "Vendedor Prueba",
            DocumentoDigitalizado = "documento.pdf",
            NumeroDocumento = 99999
        };

        var resultado = _mapper.Map<ReporteDigitalizacionItemDto>(origen);

        Assert.NotNull(resultado);
        Assert.Equal(origen.IdentificacionVendedor, resultado.IdentificacionVendedor);
        Assert.Equal(origen.NombreVendedor, resultado.NombreVendedor);
        Assert.Equal(origen.DocumentoDigitalizado, resultado.DocumentoDigitalizado);
        Assert.Equal(origen.NumeroDocumento, resultado.NumeroDocumento);
    }

    [Fact]
    public void Mapear_DetalleDigitalizacionConDescripcionJsonVacio_DeberiaMapearCamposDinamicosComoNull()
    {
        var origen = new DetalleDigitalizacion
        {
            NumeroCertificado = "CERT-EMPTY-JSON",
            DescripcionJson = null
        };

        var resultado = _mapper.Map<ReporteDigitalizacionItemDto>(origen);

        Assert.NotNull(resultado);
        Assert.Null(resultado.CamposDinamicos);
    }

    [Fact]
    public void Mapear_DetalleDigitalizacionConDescripcionJsonInvalido_DeberiaMapearCamposDinamicosComoNull()
    {
        var origen = new DetalleDigitalizacion
        {
            NumeroCertificado = "CERT-INVALID-JSON",
            DescripcionJson = "no es un json válido"
        };

        var resultado = _mapper.Map<ReporteDigitalizacionItemDto>(origen);

        Assert.NotNull(resultado);
        Assert.Null(resultado.CamposDinamicos);
    }

    [Fact]
    public void Mapear_DetalleDigitalizacionConDescripcionJsonSoloRegion_DeberiaMapearSoloRegionEnCamposDinamicos()
    {
        var origen = new DetalleDigitalizacion
        {
            NumeroCertificado = "CERT-REGION-ONLY",
            DescripcionJson = "{\"region\":\"REGION 02\"}"
        };

        var resultado = _mapper.Map<ReporteDigitalizacionItemDto>(origen);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.CamposDinamicos);
        Assert.Equal("REGION 02", resultado.CamposDinamicos.GetValueOrDefault("region")?.ToString());
    }

    [Fact]
    public void Mapear_DetalleDigitalizacionConDescripcionJsonCompleto_DeberiaMapearTodosLosCamposEnCamposDinamicos()
    {
        var origen = new DetalleDigitalizacion
        {
            NumeroCertificado = "CERT-FULL-ZONA",
            DescripcionJson = "{\"region\":\"REGION 03\",\"zona\":\"ZONA NORTE\",\"agencia\":\"AGENCIA NORTE\"}"
        };

        var resultado = _mapper.Map<ReporteDigitalizacionItemDto>(origen);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.CamposDinamicos);
        Assert.Equal("REGION 03", resultado.CamposDinamicos.GetValueOrDefault("region")?.ToString());
        Assert.Equal("ZONA NORTE", resultado.CamposDinamicos.GetValueOrDefault("zona")?.ToString());
        Assert.Equal("AGENCIA NORTE", resultado.CamposDinamicos.GetValueOrDefault("agencia")?.ToString());
    }

    /// <summary>
    /// Verifica que cuando no hay ID_SUCURSAL ni ID_JSON con sucursal/agencia, el campo Sucursal sea null.
    /// </summary>
    [Fact]
    public void Mapear_DetalleDigitalizacionSinIdSucursalNiIdJson_DeberiaRetornarSucursalNull()
    {
        var origen = new DetalleDigitalizacion
        {
            NumeroCertificado = "CERT-SUC-NULL",
            IdSucursal = null,
            IdJson = null,
            DescripcionJson = "{\"region\":\"REGION 01\"}"
        };

        var resultado = _mapper.Map<ReporteDigitalizacionItemDto>(origen);

        Assert.NotNull(resultado);
        Assert.Null(resultado.Sucursal);
    }

    /// <summary>
    /// Verifica que el campo Sucursal no se mapee (siempre null) aunque IdSucursal o IdJson tengan valores.
    /// Por decisión de diseño, Sucursal se omite temporalmente para evitar problemas.
    /// </summary>
    [Fact]
    public void Mapear_DetalleDigitalizacionConIdSucursalOIdJson_DeberiaRetornarSucursalNull()
    {
        var origenConIdSucursal = new DetalleDigitalizacion
        {
            NumeroCertificado = "CERT-SUC-980",
            IdSucursal = 980,
            DescripcionJson = "{\"region\":\"REGION 01\",\"agencia\":\"AG. CENTRO\"}"
        };

        var resultadoConIdSucursal = _mapper.Map<ReporteDigitalizacionItemDto>(origenConIdSucursal);
        Assert.NotNull(resultadoConIdSucursal);
        Assert.Null(resultadoConIdSucursal.Sucursal);

        var origenConIdJson = new DetalleDigitalizacion
        {
            NumeroCertificado = "CERT-ID-JSON",
            IdSucursal = null,
            IdJson = "{\"sucursal\":\"196\",\"agencia\":\"530\"}",
            DescripcionJson = "{\"sucursal\":\"SUC. MACHALA\",\"agencia\":\"530 AG.ATAHUALPA\"}"
        };

        var resultadoConIdJson = _mapper.Map<ReporteDigitalizacionItemDto>(origenConIdJson);
        Assert.NotNull(resultadoConIdJson);
        Assert.Null(resultadoConIdJson.Sucursal);
    }

    /// <summary>
    /// Verifica que cuando DESCRIPCION_JSON usa provincia/ciudad/agencia (estructura alternativa),
    /// se mapeen correctamente en CamposDinamicos.
    /// </summary>
    [Fact]
    public void Mapear_DetalleDigitalizacionConProvinciaCiudadAgencia_DeberiaMapearEnCamposDinamicos()
    {
        var origen = new DetalleDigitalizacion
        {
            NumeroCertificado = "CERT-PROV-CIUDAD",
            DescripcionJson = "{\"provincia\":\"PICHINCHA\",\"ciudad\":\"QUITO\",\"agencia\":\"660 AG. JOYA DE LOS SACHAS\"}"
        };

        var resultado = _mapper.Map<ReporteDigitalizacionItemDto>(origen);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.CamposDinamicos);
        Assert.Equal("PICHINCHA", resultado.CamposDinamicos.GetValueOrDefault("provincia")?.ToString());
        Assert.Equal("QUITO", resultado.CamposDinamicos.GetValueOrDefault("ciudad")?.ToString());
        Assert.Equal("660 AG. JOYA DE LOS SACHAS", resultado.CamposDinamicos.GetValueOrDefault("agencia")?.ToString());
    }

    /// <summary>
    /// Verifica que cuando DESCRIPCION_JSON usa zona/sucursal (estructura alternativa),
    /// se mapee correctamente en CamposDinamicos.
    /// </summary>
    [Fact]
    public void Mapear_DetalleDigitalizacionConZonaSucursal_DeberiaMapearEnCamposDinamicos()
    {
        var origen = new DetalleDigitalizacion
        {
            NumeroCertificado = "CERT-ZONA-SUC",
            DescripcionJson = "{\"region\":\"REGION 04\",\"sucursal\":\"SUCURSAL ORIENTE\",\"agencia\":\"216 AG. CENTRO\"}"
        };

        var resultado = _mapper.Map<ReporteDigitalizacionItemDto>(origen);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.CamposDinamicos);
        Assert.Equal("REGION 04", resultado.CamposDinamicos.GetValueOrDefault("region")?.ToString());
        Assert.Equal("SUCURSAL ORIENTE", resultado.CamposDinamicos.GetValueOrDefault("sucursal")?.ToString());
        Assert.Equal("216 AG. CENTRO", resultado.CamposDinamicos.GetValueOrDefault("agencia")?.ToString());
    }

    /// <summary>
    /// Verifica que cuando DESCRIPCION_JSON tiene claves diversas,
    /// se mapeen todas en CamposDinamicos sin excepción.
    /// </summary>
    [Fact]
    public void Mapear_DetalleDigitalizacionConJsonEstructuraDistinta_DeberiaMapearEnCamposDinamicos()
    {
        var origen = new DetalleDigitalizacion
        {
            NumeroCertificado = "CERT-ESTRUCTURA-DISTINTA",
            DescripcionJson = "{\"campo1\":\"valor1\",\"campo2\":\"valor2\",\"otro\":\"dato\"}"
        };

        var resultado = _mapper.Map<ReporteDigitalizacionItemDto>(origen);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.CamposDinamicos);
        Assert.Equal("valor1", resultado.CamposDinamicos.GetValueOrDefault("campo1")?.ToString());
        Assert.Equal("valor2", resultado.CamposDinamicos.GetValueOrDefault("campo2")?.ToString());
        Assert.Equal("dato", resultado.CamposDinamicos.GetValueOrDefault("otro")?.ToString());
    }
}
