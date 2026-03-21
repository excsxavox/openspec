using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="LiquidacionPagosMensualesDesgloseConsultaComun"/>.
/// </summary>
public class LiquidacionPagosMensualesDesgloseConsultaComunPruebasUnitarias
{
    private const string FechaHastaValida = "31/01/2024";
    private const string FechaDesdeValida = "01/01/2024";

    private static ReportesDbContext CrearContextoInMemory()
    {
        var opciones = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new ReportesDbContext(opciones);
    }

    [Fact]
    public void CrearConsultaRequestDesdeExportar_DeberiaMapearPropiedadesAlConsultaRequest()
    {
        var productos = new List<string> { "10", "20" };
        var planes = new List<string> { "5" };
        var sponsors = new List<string> { "3" };
        var grupoProducto = new List<string> { "2" };

        var exportar = new LiquidacionTotalesCabeceraExportarRequest(
            FechaHastaValida,
            FechaDesdeValida,
            productos,
            planes,
            sponsors,
            grupoProducto);

        var consulta = LiquidacionPagosMensualesDesgloseConsultaComun.CrearConsultaRequestDesdeExportar(exportar);

        Assert.Equal(exportar.FechaHasta, consulta.FechaHasta);
        Assert.Equal(exportar.FechaDesde, consulta.FechaDesde);
        Assert.Same(productos, consulta.Productos);
        Assert.Same(planes, consulta.Planes);
        Assert.Same(sponsors, consulta.Sponsors);
        Assert.Same(grupoProducto, consulta.GrupoProducto);
    }

    [Fact]
    public async Task ConstruirConsultaAgregadaPrimerPago_ConBaseVacia_DeberiaRetornarListaVacia()
    {
        await using var contexto = CrearContextoInMemory();
        var solicitud = new LiquidacionTotalesCabeceraConsultaRequest(
            FechaHastaValida,
            FechaDesdeValida);

        var consulta = LiquidacionPagosMensualesDesgloseConsultaComun.ConstruirConsultaAgregadaPrimerPago(
            contexto,
            solicitud);

        var resultado = await consulta.ToListAsync();

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ConstruirConsultaAgregadaPrimerPago_ConFiltrosOpcionales_DeberiaEjecutarConsultaSinFilas()
    {
        await using var contexto = CrearContextoInMemory();
        var solicitud = new LiquidacionTotalesCabeceraConsultaRequest(
            FechaHastaValida,
            FechaDesde: null,
            Productos: new List<string> { "1", "  ", "x" },
            Planes: new List<string> { "100" },
            Sponsors: new List<string> { "7" },
            GrupoProducto: new List<string> { "8" });

        var consulta = LiquidacionPagosMensualesDesgloseConsultaComun.ConstruirConsultaAgregadaPrimerPago(
            contexto,
            solicitud);

        var resultado = await consulta.ToListAsync();

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ConstruirConsultaAgregadaSegundoPago_ConBaseVacia_DeberiaRetornarListaVacia()
    {
        await using var contexto = CrearContextoInMemory();
        var solicitud = new LiquidacionTotalesCabeceraConsultaRequest(FechaHastaValida, FechaDesdeValida);

        var consulta = LiquidacionPagosMensualesDesgloseConsultaComun.ConstruirConsultaAgregadaSegundoPago(
            contexto,
            solicitud);

        var resultado = await consulta.ToListAsync();

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public void ConstruirConsultaAgregadaPrimerPago_ConFechaHastaInvalida_DeberiaLanzarArgumentException()
    {
        using var contexto = CrearContextoInMemory();
        var solicitud = new LiquidacionTotalesCabeceraConsultaRequest(
            FechaHasta: "",
            FechaDesde: FechaDesdeValida);

        var ex = Assert.Throws<ArgumentException>(() =>
            LiquidacionPagosMensualesDesgloseConsultaComun.ConstruirConsultaAgregadaPrimerPago(contexto, solicitud));

        Assert.Contains("FechaHasta", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ConstruirConsultaAgregadaSegundoPago_ConFechaDesdeInvalida_DeberiaLanzar()
    {
        using var contexto = CrearContextoInMemory();
        var solicitud = new LiquidacionTotalesCabeceraConsultaRequest(
            FechaHastaValida,
            FechaDesde: "no-es-fecha");

        Assert.Throws<ArgumentException>(() =>
            LiquidacionPagosMensualesDesgloseConsultaComun.ConstruirConsultaAgregadaSegundoPago(contexto, solicitud));
    }

    [Fact]
    public void OrdenarResultadoDesglose_PrimerPago_DeberiaOrdenarPorAnioMesEmpresaPlan()
    {
        var datos = new List<LiquidacionPagosMensualesPrimerPagoDesgloseItemDto>
        {
            new()
            {
                Anio = 2024,
                Mes = 2,
                IdEmpresa = 2,
                IdPlanProducto = 1
            },
            new()
            {
                Anio = 2023,
                Mes = 12,
                IdEmpresa = 1,
                IdPlanProducto = 99
            },
            new()
            {
                Anio = 2024,
                Mes = 1,
                IdEmpresa = 1,
                IdPlanProducto = 5
            }
        }.AsQueryable();

        var ordenado = LiquidacionPagosMensualesDesgloseConsultaComun.OrdenarResultadoDesglose(datos).ToList();

        Assert.Equal(2023, ordenado[0].Anio);
        Assert.Equal(2024, ordenado[1].Anio);
        Assert.Equal(1, ordenado[1].Mes);
        Assert.Equal(2, ordenado[2].Mes);
    }

    [Fact]
    public void OrdenarResultadoDesglose_SegundoPago_DeberiaOrdenarPorAnioMesEmpresaPlan()
    {
        var datos = new List<LiquidacionPagosMensualesSegundoPagoDesgloseItemDto>
        {
            new()
            {
                Anio = 2025,
                Mes = 1,
                IdEmpresa = 10,
                IdPlanProducto = 3
            },
            new()
            {
                Anio = 2025,
                Mes = 1,
                IdEmpresa = 5,
                IdPlanProducto = 100
            }
        }.AsQueryable();

        var ordenado = LiquidacionPagosMensualesDesgloseConsultaComun.OrdenarResultadoDesglose(datos).ToList();

        Assert.Equal((short?)5, ordenado[0].IdEmpresa);
        Assert.Equal((short?)10, ordenado[1].IdEmpresa);
    }
}
