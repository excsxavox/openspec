using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Respuesta de <c>POST .../incentivos-por-puntos/consultar</c>: misma tubería que <c>consultar-total</c> (presupuesto, CUB, metas),
/// con una fila por <c>idLugar</c> (o detección vía CUB) y, en cada fila, <c>ventasRealizadasPorEjecutivo</c> por ese lugar.
/// </summary>
public sealed class IncentivosPorPuntosConsultarRespuestaDto
{
    /// <summary>Filas de la tabla por agencia.</summary>
    public List<IncentivosPorPuntosConsultarAgenciaFilaDto> Filas { get; set; } = new();

    /// <summary>
    /// Metadatos de paginación sobre filas de agencia: con <c>pagina</c> y <c>tamanoPagina</c> en el cuerpo refleja el rebanado;
    /// sin ellos, una sola página que incluye todas las filas (<c>TamanoPagina</c> = <c>TotalRegistros</c>).
    /// </summary>
    public InformacionPaginacion? Paginado { get; set; }
}
