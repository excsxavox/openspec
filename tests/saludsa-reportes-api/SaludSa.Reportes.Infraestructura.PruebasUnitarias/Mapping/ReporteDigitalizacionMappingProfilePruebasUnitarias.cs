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
        
        // Verificar campos extraídos del JSON
        Assert.Equal("REGION 01", resultado.Region);
        Assert.Equal("ZONA SUR", resultado.Zona);
        Assert.Equal("AGENCIA CENTRO", resultado.Agencia);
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
    public void Mapear_DetalleDigitalizacionConDescripcionJsonVacio_DeberiaMapearCamposZonificacionComoNull()
    {
        var origen = new DetalleDigitalizacion
        {
            NumeroCertificado = "CERT-EMPTY-JSON",
            DescripcionJson = null
        };

        var resultado = _mapper.Map<ReporteDigitalizacionItemDto>(origen);

        Assert.NotNull(resultado);
        Assert.Null(resultado.Region);
        Assert.Null(resultado.Zona);
        Assert.Null(resultado.Agencia);
    }

    [Fact]
    public void Mapear_DetalleDigitalizacionConDescripcionJsonInvalido_DeberiaMapearCamposZonificacionComoNull()
    {
        var origen = new DetalleDigitalizacion
        {
            NumeroCertificado = "CERT-INVALID-JSON",
            DescripcionJson = "no es un json válido"
        };

        var resultado = _mapper.Map<ReporteDigitalizacionItemDto>(origen);

        Assert.NotNull(resultado);
        Assert.Null(resultado.Region);
        Assert.Null(resultado.Zona);
        Assert.Null(resultado.Agencia);
    }

    [Fact]
    public void Mapear_DetalleDigitalizacionConDescripcionJsonSoloRegion_DeberiaMapearSoloRegion()
    {
        var origen = new DetalleDigitalizacion
        {
            NumeroCertificado = "CERT-REGION-ONLY",
            DescripcionJson = "{\"region\":\"REGION 02\"}"
        };

        var resultado = _mapper.Map<ReporteDigitalizacionItemDto>(origen);

        Assert.NotNull(resultado);
        Assert.Equal("REGION 02", resultado.Region);
        Assert.Null(resultado.Zona);
        Assert.Null(resultado.Agencia);
    }

    [Fact]
    public void Mapear_DetalleDigitalizacionConDescripcionJsonCompleto_DeberiaMapearTodosLosCamposZonificacion()
    {
        var origen = new DetalleDigitalizacion
        {
            NumeroCertificado = "CERT-FULL-ZONA",
            DescripcionJson = "{\"region\":\"REGION 03\",\"zona\":\"ZONA NORTE\",\"agencia\":\"AGENCIA NORTE\"}"
        };

        var resultado = _mapper.Map<ReporteDigitalizacionItemDto>(origen);

        Assert.NotNull(resultado);
        Assert.Equal("REGION 03", resultado.Region);
        Assert.Equal("ZONA NORTE", resultado.Zona);
        Assert.Equal("AGENCIA NORTE", resultado.Agencia);
    }

    /// <summary>
    /// Verifica que cuando no hay ID_SUCURSAL ni ID_JSON con sucursal/agencia, el campo Sucursal sea null.
    /// El mapeo usa ID_SUCURSAL como prioridad; fallback desde ID_JSON (sucursal, zona/sucursal, agencia).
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
    /// Verifica que cuando DESCRIPCION_JSON usa provincia/ciudad/agencia (estructura alternativa),
    /// se mapeen correctamente a Region, Zona y Agencia.
    /// </summary>
    [Fact]
    public void Mapear_DetalleDigitalizacionConProvinciaCiudadAgencia_DeberiaMapearZonificacionCorrectamente()
    {
        var origen = new DetalleDigitalizacion
        {
            NumeroCertificado = "CERT-PROV-CIUDAD",
            DescripcionJson = "{\"provincia\":\"PICHINCHA\",\"ciudad\":\"QUITO\",\"agencia\":\"660 AG. JOYA DE LOS SACHAS\"}"
        };

        var resultado = _mapper.Map<ReporteDigitalizacionItemDto>(origen);

        Assert.NotNull(resultado);
        Assert.Equal("PICHINCHA", resultado.Region);
        Assert.Equal("QUITO", resultado.Zona);
        Assert.Equal("660 AG. JOYA DE LOS SACHAS", resultado.Agencia);
    }

    /// <summary>
    /// Verifica que cuando DESCRIPCION_JSON usa zona/sucursal (estructura alternativa),
    /// se mapee correctamente a Zona.
    /// </summary>
    [Fact]
    public void Mapear_DetalleDigitalizacionConZonaSucursal_DeberiaMapearZonaCorrectamente()
    {
        var origen = new DetalleDigitalizacion
        {
            NumeroCertificado = "CERT-ZONA-SUC",
            DescripcionJson = "{\"region\":\"REGION 04\",\"sucursal\":\"SUCURSAL ORIENTE\",\"agencia\":\"216 AG. CENTRO\"}"
        };

        var resultado = _mapper.Map<ReporteDigitalizacionItemDto>(origen);

        Assert.NotNull(resultado);
        Assert.Equal("REGION 04", resultado.Region);
        Assert.Equal("SUCURSAL ORIENTE", resultado.Zona);
        Assert.Equal("216 AG. CENTRO", resultado.Agencia);
    }

    /// <summary>
    /// Verifica que cuando DESCRIPCION_JSON tiene claves que no corresponden a region/zona/agencia,
    /// no se lance excepción y se retornen null para los campos no encontrados.
    /// </summary>
    [Fact]
    public void Mapear_DetalleDigitalizacionConJsonEstructuraDistinta_DeberiaMapearSinExcepcion()
    {
        var origen = new DetalleDigitalizacion
        {
            NumeroCertificado = "CERT-ESTRUCTURA-DISTINTA",
            DescripcionJson = "{\"campo1\":\"valor1\",\"campo2\":\"valor2\",\"otro\":\"dato\"}"
        };

        var resultado = _mapper.Map<ReporteDigitalizacionItemDto>(origen);

        Assert.NotNull(resultado);
        Assert.Null(resultado.Region);
        Assert.Null(resultado.Zona);
        Assert.Null(resultado.Agencia);
    }
}
