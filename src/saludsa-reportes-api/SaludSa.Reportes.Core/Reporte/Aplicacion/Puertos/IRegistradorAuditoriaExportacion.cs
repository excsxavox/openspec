using Reportes.Aplicacion.Contratos;

namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Puerto para registrar eventos de auditoría de reportes (exportación y consulta).
/// La implementación se encarga del enriquecimiento con contexto HTTP (usuario, perfil, IP).
/// </summary>
public interface IRegistradorAuditoriaExportacion
{
    /// <summary>
    /// Genera el nombre del archivo con estructura: Rpt{TipoReporte}_{nombreSponsor}_{usuario}_{fecha}_{secuencial}.xlsx.
    /// Usa secuencial de base de datos (recomendado).
    /// </summary>
    /// <param name="nombreTipoReporte">Tipo o nombre del reporte.</param>
    /// <param name="nombreSponsor">Nombre del sponsor (opcional). Si es null, se usa "General".</param>
    /// <param name="fechaDesdeFiltro">Fecha desde del filtro (opcional).</param>
    /// <param name="fechaHastaFiltro">Fecha hasta del filtro (opcional).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Nombre del archivo con secuencial único.</returns>
    Task<string> GenerarNombreArchivoAsync(
        string nombreTipoReporte,
        string? nombreSponsor = null,
        DateTime? fechaDesdeFiltro = null,
        DateTime? fechaHastaFiltro = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Genera el nombre del archivo y registra la descarga cuando la petición viene de otro microservicio (ej. Ventas).
    /// Usa el usuario proporcionado en lugar del contexto HTTP.
    /// </summary>
    /// <param name="nombreTipoReporte">Tipo o nombre del reporte (ej. "VentasRealizadas", "VentasPendientes").</param>
    /// <param name="nombreSponsor">Nombre del sponsor.</param>
    /// <param name="usuario">Usuario que realiza la descarga.</param>
    /// <param name="fechaDesdeFiltro">Fecha desde del filtro (opcional).</param>
    /// <param name="fechaHastaFiltro">Fecha hasta del filtro (opcional).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Nombre del archivo con secuencial único.</returns>
    Task<string> GenerarNombreArchivoParaDescargaExternaAsync(
        string nombreTipoReporte,
        string nombreSponsor,
        string usuario,
        DateTime? fechaDesdeFiltro = null,
        DateTime? fechaHastaFiltro = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Registra un evento de auditoría de consulta de reporte.
    /// </summary>
    Task RegistrarConsultaAsync(
        string tipoReporte,
        string? subreporte,
        object? filtros,
        int? cantidadRegistros,
        string resultadoOperacion,
        string? mensajeDetalle = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Registra un evento de auditoría de exportación.
    /// </summary>
    /// <param name="request">Parámetros de la auditoría de exportación.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    Task RegistrarAsync(
        RegistrarAuditoriaExportacionRequest request,
        CancellationToken cancellationToken = default);
}
