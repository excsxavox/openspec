namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Respuesta de <c>POST .../incentivos-por-puntos/consultar-total</c>: tabla por meses y fila <c>TOTALES</c>;
/// el conteo de ejecutivos por mes sale de <c>Incentivos.Presupuesto</c> (suma de <c>NumeroVendedores</c> por compañía y lugares del filtro).
/// </summary>
public class IncentivosPorPuntosConsultarTotalRespuestaDto
{
    /// <summary>Filas ordenadas por mes dentro del rango solicitado y la fila <c>TOTALES</c> al final cuando el caso de uso la incluye.</summary>
    public List<IncentivosPorPuntosTablaPorMesFilaDto> Filas { get; set; } = new();
}
