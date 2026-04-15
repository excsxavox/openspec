using SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;
using SaludSa.Ventas.Api.PuntosFinales.Venta.v1;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.Servicios.Incentivos;

/// <summary>
/// Construye las respuestas HTTP de incentivos por puntos por agencia (consulta por lugar y tabla por mes).
/// </summary>
public interface IIncentivosPorPuntosConsultaAgenciaTablaServicio
{
    /// <summary>
    /// Arma la respuesta de <c>POST incentivos-por-puntos/consultar</c> sin paginar filas de agencia.
    /// </summary>
    Task<IncentivosPorPuntosConsultarRespuestaDto> ConstruirRespuestaConsultarSinPaginacionAsync(
        ConsultarIncentivosPorAgenciaRequest plantilla,
        IReadOnlyList<Guid> idsLugarEnOrden,
        ConsultarIncentivosPorVentasRequest requestVentas,
        CancellationToken cancellationToken);

    /// <summary>
    /// Arma la respuesta de <c>POST incentivos-por-puntos/consultar-total</c>.
    /// </summary>
    Task<IncentivosPorPuntosConsultarTotalRespuestaDto> ConstruirRespuestaTotalAsync(
        ConsultarIncentivosPorAgenciaRequest solicitudSinPaginacion,
        CancellationToken cancellationToken);
}
