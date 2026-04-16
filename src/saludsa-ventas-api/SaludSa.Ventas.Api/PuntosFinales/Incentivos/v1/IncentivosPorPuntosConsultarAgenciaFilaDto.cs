using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Fila de salida de <c>POST .../incentivos-por-puntos/consultar</c>, alineada a la tabla por agencia:
/// número de vendedores por mes (claves como <c>ENE - 2025</c>), totales del período y, por cada <c>idLugar</c>,
/// el detalle «ventas realizadas» por vendedor (puntos vendidos, cobrados, no digitalizados, etc.).
/// </summary>
public sealed class IncentivosPorPuntosConsultarAgenciaFilaDto
{
    /// <summary>GUID del lugar en <c>Ventas.ZonificacionVenta.IdLugar</c>; vacío en la fila consolidada cuando no se filtró por lugares.</summary>
    public string IdLugar { get; set; } = string.Empty;

    /// <summary>Código numérico inicial del nombre de agencia en Usuarios cuando aplica (p. ej. <c>800</c> de «800 AG. Matriz»).</summary>
    public string CodigoAgencia { get; set; } = string.Empty;

    /// <summary>Texto jerárquico para la UI (p. ej. «Centro Sur / 800 AG. Matriz») o <c>Consolidado</c>.</summary>
    public string TextoAgencia { get; set; } = string.Empty;

    /// <summary>Número de vendedores/ejecutivos por mes; la clave es la etiqueta del mes del dominio (p. ej. <c>ENE - 2025</c>).</summary>
    public Dictionary<string, int> NumeroVendedoresPorMes { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Meta del período en la unidad indicada por <see cref="MetaDelPeriodoEsEnPuntos"/>.</summary>
    public decimal MetaAgenciaEnElPeriodo { get; set; }

    /// <summary>Si es <c>true</c>, <see cref="MetaAgenciaEnElPeriodo"/> está en puntos; si es <c>false</c>, la meta sigue otro esquema (p. ej. ventas).</summary>
    public bool MetaDelPeriodoEsEnPuntos { get; set; }

    /// <summary>Número de ventas del período en el universo filtrado (fila <c>TOTALES</c> del caso de uso).</summary>
    public decimal NumeroVentasAgenciasDelPeriodo { get; set; }

    /// <summary>Suma de puntos cobrados en el período.</summary>
    public decimal PuntosCobradosEnElPeriodo { get; set; }

    /// <summary>Suma de puntos no digitalizados en el período.</summary>
    public decimal PuntosNoDigitalizadosEnElPeriodo { get; set; }

    /// <summary>Cumplimiento formateado (misma regla que <c>consultar-total</c>).</summary>
    public string Cumplimiento { get; set; } = string.Empty;

    /// <summary>
    /// Filas alineadas a la grilla «Ventas realizadas» para este <see cref="IdLugar"/> (identificación, nombre, perfil, agencia con vigencia, rubros de puntos).
    /// En fila consolidada sin <c>idLugar</c> incluye todos los ejecutivos del alcance; cada elemento trae su <see cref="IncentivoVentaRealizadaEjecutivoDto.IdLugar"/>.
    /// </summary>
    public List<IncentivoVentaRealizadaEjecutivoDto> VentasRealizadasPorEjecutivo { get; set; } = new();
}
