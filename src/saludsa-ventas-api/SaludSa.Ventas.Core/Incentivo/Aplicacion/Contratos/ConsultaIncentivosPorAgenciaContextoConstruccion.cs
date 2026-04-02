namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Contexto compartido por la cadena de responsabilidad que construye la tabla de incentivos por agencia.
/// Cada manejador puede leer la solicitud y mutar <see cref="Filas"/>.
/// </summary>
public class ConsultaIncentivosPorAgenciaContextoConstruccion
{
    /// <summary>
    /// Inicializa el contexto con la solicitud de consulta y una lista de filas vacía.
    /// </summary>
    /// <param name="solicitud">Filtros de la consulta.</param>
    public ConsultaIncentivosPorAgenciaContextoConstruccion(ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        Solicitud = solicitud ?? throw new ArgumentNullException(nameof(solicitud));
        Filas = new List<FilaTablaIncentivosPorAgenciaDto>();
    }

    /// <summary>
    /// Solicitud original con sponsor, periodo, región, zona, agencia y fechas.
    /// </summary>
    public ConsultarIncentivosPorAgenciaSolicitudDto Solicitud { get; }

    /// <summary>
    /// Filas de la tabla en construcción (mensuales y eventual fila de totales).
    /// </summary>
    public List<FilaTablaIncentivosPorAgenciaDto> Filas { get; }
}
