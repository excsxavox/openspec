using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Respuesta de <c>POST .../incentivos-por-puntos/consultar</c>: misma tubería que <c>consultar-total</c> (presupuesto, CUB, metas),
/// con una fila por <c>idLugar</c> o una sola fila consolidada si no se envían lugares.
/// </summary>
public sealed class IncentivosPorPuntosConsultarRespuestaDto
{
    /// <summary>Filas de la tabla por agencia.</summary>
    public List<IncentivosPorPuntosConsultarAgenciaFilaDto> Filas { get; set; } = new();

    /// <summary>Presente cuando el cuerpo incluye <c>pagina</c> y <c>tamanoPagina</c> (paginación sobre filas de agencia).</summary>
    public InformacionPaginacion? Paginado { get; set; }
}
