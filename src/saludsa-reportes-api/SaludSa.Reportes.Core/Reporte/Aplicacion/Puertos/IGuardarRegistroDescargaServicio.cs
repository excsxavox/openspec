namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Puerto para guardar el registro de descarga en la tabla DescargasReportes.
/// Persiste la información de cada exportación (tipo, usuario, secuencial, fechas).
/// </summary>
public interface IGuardarRegistroDescargaServicio
{
    /// <summary>
    /// Guarda el registro de descarga en la base de datos.
    /// </summary>
    /// <param name="tipoReporte">Tipo o nombre del reporte.</param>
    /// <param name="usuario">Usuario que realizó la descarga.</param>
    /// <param name="secuencial">Número secuencial asignado.</param>
    /// <param name="fechaDesdeFiltro">Fecha desde del filtro (opcional).</param>
    /// <param name="fechaHastaFiltro">Fecha hasta del filtro (opcional).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    Task GuardarRegistroAsync(
        string tipoReporte,
        string usuario,
        int secuencial,
        DateTime? fechaDesdeFiltro = null,
        DateTime? fechaHastaFiltro = null,
        CancellationToken cancellationToken = default);
}
