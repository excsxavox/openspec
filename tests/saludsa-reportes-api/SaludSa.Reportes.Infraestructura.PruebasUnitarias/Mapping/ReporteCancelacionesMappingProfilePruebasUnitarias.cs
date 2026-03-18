using AutoMapper;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Mapping;
using SaludSa.Compartido.Utilities.Fecha;
using Xunit;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Mapping;

/// <summary>
/// Pruebas unitarias para <see cref="ReporteCancelacionesMappingProfile"/>.
/// </summary>
public class ReporteCancelacionesMappingProfilePruebasUnitarias
{
    private readonly IMapper _mapper;

    public ReporteCancelacionesMappingProfilePruebasUnitarias()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ReporteCancelacionesMappingProfile>());
        _mapper = config.CreateMapper();
    }

    [Fact]
    public void Mapear_HechoCancelacionMinimo_DeberiaMapearAReporteCancelacionesItemDto()
    {
        var origen = new HechoCancelacion
        {
            ResponsableCancelacion = "Responsable Test",
            Sponsor = "Sponsor Test",
            CmpNombreGrupoProducto = "Grupo",
            CmpProducto = "Producto A",
            CmpPlanProducto = "Plan Básico",
            NumeroCertificado = "CERT-001",
            IdentificacionTitular = "1234567890",
            NombreTitular = "Nombre Titular",
            FechaVenta = new DateTime(2025, 2, 15, 10, 30, 0),
            CuotasCobradas = 5,
            IdentificacionVendedor = "111",
            NombreVendedor = "Vendedor Test",
            Estado = "Cancelado",
            FechaRegistro = new DateTime(2025, 2, 20, 14, 0, 0),
            MotivoCancelacion = "Motivo test",
            Observaciones = "Obs",
            Canal = "Web",
            DescripcionJson = "{\"region\":\"Costa\"}"
        };

        var resultado = _mapper.Map<ReporteCancelacionesItemDto>(origen);

        Assert.NotNull(resultado);
        Assert.Equal(origen.ResponsableCancelacion, resultado.ResponsableCancelacion);
        Assert.Equal(origen.Sponsor, resultado.Sponsor);
        Assert.Equal(origen.CmpNombreGrupoProducto, resultado.CmpNombreGrupoProducto);
        Assert.Equal(origen.CmpProducto, resultado.CmpProducto);
        Assert.Equal(origen.CmpPlanProducto, resultado.CmpPlanProducto);
        Assert.Equal(origen.NumeroCertificado, resultado.NumeroCertificado);
        Assert.Equal(origen.IdentificacionTitular, resultado.IdentificacionTitular);
        Assert.Equal(origen.NombreTitular, resultado.NombreTitular);
        Assert.Equal(Formato.DateTimeToString(origen.FechaVenta), resultado.FechaVenta);
        Assert.Equal(origen.CuotasCobradas, resultado.CuotasCobradas);
        Assert.Equal(origen.IdentificacionVendedor, resultado.IdentificacionVendedor);
        Assert.Equal(origen.NombreVendedor, resultado.NombreVendedor);
        Assert.Equal(origen.Estado, resultado.Amostrar);
        Assert.Equal(Formato.DateTimeToString(origen.FechaRegistro), resultado.FechaRegistro);
        Assert.Equal(origen.MotivoCancelacion, resultado.MotivoCancelacion);
        Assert.Equal(origen.Observaciones, resultado.Observaciones);
        Assert.Equal(origen.Canal, resultado.Canal);
        Assert.Equal(origen.DescripcionJson, resultado.DescripcionJson);
    }

    [Fact]
    public void Mapear_HechoCancelacionConProductoSinPlan_DeberiaNormalizarCmpPlanProductoConProducto()
    {
        var origen = new HechoCancelacion
        {
            CmpPlanProducto = "PRODUCTO SIN PLAN",
            CmpProducto = "Producto Premium",
            NumeroCertificado = "CERT-002"
        };

        var resultado = _mapper.Map<ReporteCancelacionesItemDto>(origen);

        Assert.NotNull(resultado);
        Assert.Equal("Producto Premium", resultado.CmpPlanProducto);
        Assert.Equal(origen.CmpProducto, resultado.CmpProducto);
    }
}
