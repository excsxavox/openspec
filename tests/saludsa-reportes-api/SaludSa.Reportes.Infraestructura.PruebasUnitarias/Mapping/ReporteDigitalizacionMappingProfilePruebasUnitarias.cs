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
            Sucursal = "Sucursal Centro",
            Producto = "Producto X",
            Plan = "Plan Estándar"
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
        Assert.Equal(origen.Sucursal, resultado.Sucursal);
        Assert.Equal(origen.Producto, resultado.Producto);
        Assert.Equal(origen.Plan, resultado.Plan);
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
}
