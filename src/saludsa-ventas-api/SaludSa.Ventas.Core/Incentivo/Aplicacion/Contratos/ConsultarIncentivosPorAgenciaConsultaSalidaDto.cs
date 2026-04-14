using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Cuerpo de datos de la consulta de incentivos por agencia: tabla mensual/totales y detalle CUB por periodo.
/// </summary>
public class ConsultarIncentivosPorAgenciaConsultaSalidaDto
{
    /// <summary>Filas de la tabla (página actual si hubo paginación en la solicitud).</summary>
    public List<FilaTablaIncentivosPorAgenciaDto> Filas { get; set; } = new();

    /// <summary>Ventas con primera cuota CUB agrupadas por mes del rango solicitado (siempre el periodo completo).</summary>
    public List<VentasPrimeraCuotaCubMesRespuestaDto> VentasPrimeraCuotaCubPorPeriodo { get; set; } = new();

    /// <summary>Distribución de filas CUB por zona (tras filtro por criterios de zona de la solicitud si aplica).</summary>
    public List<VentasPrimeraCuotaCubDistribucionPorZonaRespuestaDto> DistribucionPrimeraCuotaCubPorZona { get; set; } = new();

    /// <summary>Metadatos de paginación cuando la solicitud incluye <c>pagina</c> y <c>tamanoPagina</c>; null si no aplica.</summary>
    public InformacionPaginacion? Paginado { get; set; }

    /// <summary>
    /// Desglose «ventas realizadas» por vendedor y agencia (rubros de puntos agregados en el periodo), cuando la solicitud activa
    /// <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.IncluirDesgloseVentasRealizadasPorEjecutivo"/>.
    /// </summary>
    public List<IncentivoVentaRealizadaEjecutivoDto> VentasRealizadasPorEjecutivo { get; set; } = new();
}
