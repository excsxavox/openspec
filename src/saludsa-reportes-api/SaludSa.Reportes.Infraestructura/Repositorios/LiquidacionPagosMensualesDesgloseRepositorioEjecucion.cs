using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Ejecución compartida (paginación, exportación, manejo de errores) para repositorios de desglose de pagos mensuales.
/// </summary>
internal static class LiquidacionPagosMensualesDesgloseRepositorioEjecucion
{
#pragma warning disable S107 // Ejecución compartida entre repositorios: factoría, logger, mensaje, solicitud, paginación o exportación, construcción de consulta, orden y cancelación son dependencias explícitas del call site.
    /// <summary>
    /// Ejecuta la consulta agregada con paginación y orden estable.
    /// </summary>
    internal static async Task<(List<TDto> Datos, int TotalRegistros)> EjecutarConsultaPaginadaAsync<TDto>(
        IFabricDbContextFactory<ReportesDbContext> fabricaContexto,
        ILoggerPort logger,
        string mensajeError,
        LiquidacionTotalesCabeceraConsultaRequest solicitud,
        int pagina,
        int tamanoPagina,
        Func<ReportesDbContext, LiquidacionTotalesCabeceraConsultaRequest, IQueryable<TDto>> construirConsultaAgregada,
        Func<IQueryable<TDto>, IOrderedQueryable<TDto>> ordenar,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var contexto = await fabricaContexto.CreateDbContextAsync(cancellationToken);
            var consultaAgregada = construirConsultaAgregada(contexto, solicitud);

            var totalRegistros = await consultaAgregada.CountAsync(cancellationToken);
            var desplazamiento = (pagina - 1) * tamanoPagina;

            var consultaPagina = ordenar(consultaAgregada)
                .Skip(desplazamiento)
                .Take(tamanoPagina);
            var datos = await consultaPagina.ToListAsync(cancellationToken);

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            logger.Error(mensajeError, ex);
            throw new ErrorOperacionException(mensajeError, ex);
        }
    }

    /// <summary>
    /// Ejecuta la consulta agregada completa para exportación.
    /// </summary>
    internal static async Task<List<TDto>> EjecutarConsultaExportarAsync<TDto>(
        IFabricDbContextFactory<ReportesDbContext> fabricaContexto,
        ILoggerPort logger,
        string mensajeError,
        LiquidacionTotalesCabeceraExportarRequest solicitudExportar,
        Func<ReportesDbContext, LiquidacionTotalesCabeceraConsultaRequest, IQueryable<TDto>> construirConsultaAgregada,
        Func<IQueryable<TDto>, IOrderedQueryable<TDto>> ordenar,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var contexto = await fabricaContexto.CreateDbContextAsync(cancellationToken);
            var solicitud = LiquidacionPagosMensualesDesgloseConsultaComun.CrearConsultaRequestDesdeExportar(solicitudExportar);
            var consultaAgregada = construirConsultaAgregada(contexto, solicitud);

            var consultaExportar = ordenar(consultaAgregada);
            return await consultaExportar.ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.Error(mensajeError, ex);
            throw new ErrorOperacionException(mensajeError, ex);
        }
    }
#pragma warning restore S107
}
