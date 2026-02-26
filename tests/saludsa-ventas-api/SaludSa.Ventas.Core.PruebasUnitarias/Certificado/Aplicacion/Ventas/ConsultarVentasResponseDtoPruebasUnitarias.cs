using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using Xunit;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarVentasResponseDto"/>.
/// </summary>
public class ConsultarVentasResponseDtoPruebasUnitarias
{
    [Fact]
    public void Constructor_PorDefecto_DeberiaInicializarPropiedadesConValoresPorDefecto()
    {
        var dto = new ConsultarVentasResponseDto();

        Assert.NotNull(dto.Datos);
        Assert.Empty(dto.Datos);
        Assert.NotNull(dto.Paginado);
        Assert.NotNull(dto.ContextoZona);
        Assert.True(dto.ContextoZona.EsSoloMiZona);
        Assert.Equal("Solo sus ventas", dto.ContextoZona.Descripcion);
        Assert.Null(dto.ContextoLugar);
    }

    [Fact]
    public void ContextoLugar_Asignacion_DeberiaConservarValor()
    {
        var idLugar = Guid.NewGuid();
        var contextoLugar = new ContextoLugarVentasDto(idLugar, EsSoloEsteLugar: true, "Solo este lugar");
        var dto = new ConsultarVentasResponseDto
        {
            ContextoLugar = contextoLugar
        };

        Assert.NotNull(dto.ContextoLugar);
        Assert.Equal(idLugar, dto.ContextoLugar.IdLugar);
        Assert.True(dto.ContextoLugar.EsSoloEsteLugar);
        Assert.Equal("Solo este lugar", dto.ContextoLugar.Descripcion);
    }

    [Fact]
    public void DatosYPaginado_Asignacion_DeberiaConservarValores()
    {
        var paginado = new InformacionPaginacion(100, 1, 10, 10);
        var dto = new ConsultarVentasResponseDto
        {
            Paginado = paginado,
            Datos = new List<VentaConClienteDto>()
        };

        Assert.NotNull(dto.Paginado);
        Assert.Equal(100, dto.Paginado.TotalRegistros);
        Assert.Equal(1, dto.Paginado.PaginaActual);
        Assert.NotNull(dto.Datos);
        Assert.Empty(dto.Datos);
    }
}
