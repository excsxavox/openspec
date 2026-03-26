namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Puerto de salida para descargas de reportes: asignar secuencial y guardar registros.
/// </summary>
public interface IDescargaReporteRepositorio
{
    /// <summary>
    /// Obtiene el último secuencial del tipo y asigna el siguiente de forma atómica (inserta registro).
    /// </summary>
    Task<int> AsignarSiguienteSecuencialAsync(
        string tipoReporte,
        string usuario,
        DateTime? fechaDesdeFiltro,
        DateTime? fechaHastaFiltro,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda el registro de descarga en la tabla DescargasReportes.
    /// </summary>
    Task GuardarRegistroAsync(
        string tipoReporte,
        string usuario,
        int secuencial,
        DateTime? fechaDesdeFiltro,
        DateTime? fechaHastaFiltro,
        CancellationToken cancellationToken = default);
}
