namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Puerto para obtener el último número secuencial y asignar el siguiente para un tipo de reporte.
/// El secuencial se reserva en la base de datos de forma atómica.
/// </summary>
public interface IAsignadorSecuencialDescargaServicio
{
    /// <summary>
    /// Obtiene el último secuencial del tipo de reporte y asigna el siguiente.
    /// Registra la descarga en la tabla DescargasReportes de forma atómica.
    /// </summary>
    /// <param name="tipoReporte">Tipo o nombre del reporte.</param>
    /// <param name="usuario">Usuario que realiza la descarga.</param>
    /// <param name="fechaDesdeFiltro">Fecha desde del filtro aplicado (opcional).</param>
    /// <param name="fechaHastaFiltro">Fecha hasta del filtro aplicado (opcional).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Número secuencial asignado para el nombre del archivo.</returns>
    Task<int> ObtenerSiguienteSecuencialAsync(
        string tipoReporte,
        string usuario,
        DateTime? fechaDesdeFiltro = null,
        DateTime? fechaHastaFiltro = null,
        CancellationToken cancellationToken = default);
}
