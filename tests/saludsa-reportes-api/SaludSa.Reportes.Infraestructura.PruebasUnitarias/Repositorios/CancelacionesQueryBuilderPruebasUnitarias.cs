using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="CancelacionesQueryBuilder"/>.
/// Verifican que la query se construye y ejecuta según TipoReporte (Retenido → retenidas,
/// Cancelado → automáticas, Consolidado/null → unión). Las entidades son keyless y no
/// permiten seed en InMemory, por lo que se valida solo que no se lance y que el resultado sea coherente (vacío).
/// </summary>
public class CancelacionesQueryBuilderPruebasUnitarias
{
    private static readonly DateTime FechaBase = new(2025, 3, 15, 0, 0, 0, DateTimeKind.Utc);

    private static ReportesDbContext CrearContextoVacio()
    {
        var options = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ReportesDbContext(options);
    }

    private static CancelacionesFiltrosConsulta CrearFiltros(
        int? tipoCancelacion = null,
        TipoReporteCancelaciones? tipoReporte = null) =>
        new(
            FechaDesde: FechaBase.AddDays(-30),
            FechaHastaExclusiva: FechaBase.AddDays(1),
            IdsGrupoProducto: [],
            IdsProducto: [],
            IdsPlan: [],
            IdsSponsor: [],
            IdsVendedor: [],
            TipoCancelacion: tipoCancelacion,
            TipoReporte: tipoReporte,
            PatronesIdJson: []);

    [Fact]
    public void ConstruirQuery_TipoReporteRetenido_DeberiaEjecutarSinLanzarYRetornarSoloFuenteRetenidas()
    {
        using var context = CrearContextoVacio();
        var filtros = CrearFiltros(tipoCancelacion: null, TipoReporteCancelaciones.Retenido);

        var query = CancelacionesQueryBuilder.ConstruirQuery(context, filtros);
        var filas = query.ToList();

        Assert.NotNull(filas);
        // Sin datos en keyless; se verifica que la rama Retenido (solo retenidas) se ejecuta sin excepción
        Assert.Empty(filas);
    }

    [Fact]
    public void ConstruirQuery_TipoReporteCancelado_DeberiaEjecutarSinLanzarYRetornarSoloFuenteAutomaticas()
    {
        using var context = CrearContextoVacio();
        var filtros = CrearFiltros(tipoCancelacion: null, TipoReporteCancelaciones.Cancelado);

        var query = CancelacionesQueryBuilder.ConstruirQuery(context, filtros);
        var filas = query.ToList();

        Assert.NotNull(filas);
        Assert.Empty(filas);
    }

    [Fact]
    public void ConstruirQuery_TipoReporteConsolidado_DeberiaEjecutarUnionSinLanzar()
    {
        using var context = CrearContextoVacio();
        var filtros = CrearFiltros(tipoCancelacion: null, TipoReporteCancelaciones.Consolidado);

        var query = CancelacionesQueryBuilder.ConstruirQuery(context, filtros);
        var filas = query.ToList();

        Assert.NotNull(filas);
        Assert.Empty(filas);
    }

    [Fact]
    public void ConstruirQuery_TipoReporteNull_DeberiaEjecutarUnionSinLanzar()
    {
        using var context = CrearContextoVacio();
        var filtros = CrearFiltros(tipoCancelacion: null, tipoReporte: null);

        var query = CancelacionesQueryBuilder.ConstruirQuery(context, filtros);
        var filas = query.ToList();

        Assert.NotNull(filas);
        Assert.Empty(filas);
    }

    [Fact]
    public void ConstruirQuery_TipoCancelacion1_DeberiaEjecutarSoloAutomaticasSinLanzar()
    {
        using var context = CrearContextoVacio();
        var filtros = CrearFiltros(tipoCancelacion: 1, tipoReporte: null);

        var query = CancelacionesQueryBuilder.ConstruirQuery(context, filtros);
        var filas = query.ToList();

        Assert.NotNull(filas);
        Assert.Empty(filas);
    }

    [Fact]
    public void ConstruirQuery_TipoCancelacion2_DeberiaEjecutarSoloRetenidasSinLanzar()
    {
        using var context = CrearContextoVacio();
        var filtros = CrearFiltros(tipoCancelacion: 2, tipoReporte: null);

        var query = CancelacionesQueryBuilder.ConstruirQuery(context, filtros);
        var filas = query.ToList();

        Assert.NotNull(filas);
        Assert.Empty(filas);
    }
}
