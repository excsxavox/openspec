using Microsoft.EntityFrameworkCore;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de descargas de reportes para registrar y obtener el secuencial del nombre de archivo.
/// </summary>
public class DescargaReporteRepositorio : IDescargaReporteRepositorio
{
    private readonly ReportesDescargasDbContext _contexto;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio con el contexto de base de datos y el logger.
    /// </summary>
    public DescargaReporteRepositorio(
        ReportesDescargasDbContext contexto,
        ILoggerPort loggerEventGrid)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<int> AsignarSiguienteSecuencialAsync(
        string tipoReporte,
        string usuario,
        DateTime? fechaDesdeFiltro,
        DateTime? fechaHastaFiltro,
        CancellationToken cancellationToken = default)
    {
        var strategy = _contexto.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaccion = await _contexto.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable,
                cancellationToken);

            try
            {
                var ultimoRegistro = await _contexto.DescargasReportes
                    .Where(d => d.TipoReporte == tipoReporte)
                    .OrderByDescending(d => d.Id)
                    .FirstOrDefaultAsync(cancellationToken);

                var siguienteSecuencial = (ultimoRegistro?.Secuencial ?? 0) + 1;

                _loggerEventGrid.Info("Secuencial asignado para descarga (desde último registro en BD)", new Dictionary<string, string>
                {
                    { "TipoReporte", tipoReporte },
                    { "Usuario", usuario },
                    { "UltimoSecuencialEnBD", (ultimoRegistro?.Secuencial ?? 0).ToString() },
                    { "SiguienteSecuencial", siguienteSecuencial.ToString() }
                });

                await GuardarRegistroEnTransaccionAsync(
                    tipoReporte, usuario, siguienteSecuencial,
                    fechaDesdeFiltro, fechaHastaFiltro, cancellationToken);

                await transaccion.CommitAsync(cancellationToken);
                return siguienteSecuencial;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                await transaccion.RollbackAsync(cancellationToken);
                const string mensaje = "Error al asignar siguiente secuencial";
                _loggerEventGrid.Error(mensaje, ex);
                throw new ErrorOperacionException(mensaje, ex);
            }
        });
    }

    /// <inheritdoc />
    public async Task GuardarRegistroAsync(
        string tipoReporte,
        string usuario,
        int secuencial,
        DateTime? fechaDesdeFiltro,
        DateTime? fechaHastaFiltro,
        CancellationToken cancellationToken = default)
    {
        await GuardarRegistroEnTransaccionAsync(
            tipoReporte, usuario, secuencial,
            fechaDesdeFiltro, fechaHastaFiltro, cancellationToken);
    }

    private async Task GuardarRegistroEnTransaccionAsync(
        string tipoReporte,
        string usuario,
        int secuencial,
        DateTime? fechaDesdeFiltro,
        DateTime? fechaHastaFiltro,
        CancellationToken cancellationToken)
    {
        var registro = new RegistroDescargaReporte
        {
            TipoReporte = tipoReporte,
            Usuario = usuario,
            Secuencial = secuencial,
            FechaDescarga = DateTime.UtcNow,
            FechaDesdeFiltro = fechaDesdeFiltro,
            FechaHastaFiltro = fechaHastaFiltro
        };

        _contexto.DescargasReportes.Add(registro);
        await _contexto.SaveChangesAsync(cancellationToken);
    }
}
