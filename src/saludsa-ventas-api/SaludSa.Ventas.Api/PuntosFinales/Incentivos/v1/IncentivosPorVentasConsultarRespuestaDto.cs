using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Respuesta de <c>POST api/ventas/v1/incentivos-por-ventas/consultar</c>: extiende la salida de incentivos por agencia (Hunter) con
/// etiquetas de cabecera alineadas a la tabla «Ventas realizadas» (ciudad y departamento según filtros de la solicitud).
/// Cada fila en <see cref="ConsultarIncentivosPorAgenciaConsultaSalidaDto.Filas"/> (no totales) expone
/// <see cref="FilaTablaIncentivosPorAgenciaDto.NumeroEjecutivos"/> (N° vendedores del mes),
/// <see cref="FilaTablaIncentivosPorAgenciaDto.MetaPeriodo"/> (meta del período / departamento),
/// <see cref="FilaTablaIncentivosPorAgenciaDto.VentasPeriodo"/> (ventas del período) y
/// <see cref="FilaTablaIncentivosPorAgenciaDto.Cumplimiento"/> (regla de tres ventas/meta en flujo Hunter).
/// </summary>
public class IncentivosPorVentasConsultarRespuestaDto : ConsultarIncentivosPorAgenciaConsultaSalidaDto
{
    /// <summary>
    /// Texto mostrable de ciudad según <c>region</c> enviada en el cuerpo (p. ej. «Quito»); vacío si no aplica.
    /// </summary>
    public string Ciudad { get; set; } = string.Empty;

    /// <summary>
    /// Texto mostrable de departamento según <c>zona</c> o <c>agencia</c> en el cuerpo (p. ej. «COMERCIAL - CALL CENTER»); vacío si no aplica.
    /// </summary>
    public string Departamento { get; set; } = string.Empty;
}
