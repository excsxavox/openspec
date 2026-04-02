namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Un renglón de la colección <see cref="FilaTablaIncentivosPorAgenciaDto.Ventas"/> del mes: resumen por sucursal (<c>Tipo</c> <c>Ejecutivo</c>) o fila por vendedor (<c>Tipo</c> <c>Agencia</c>).
/// </summary>
public class IncentivoVentasMesLineaDto
{
    /// <summary>
    /// <c>Ejecutivo</c> (tabla por agencia/sucursal, <see cref="ResumenAgencia"/>) o <c>Agencia</c> (detalle vendedor, <see cref="DetalleEjecutivo"/>); constantes en
    /// <see cref="SaludSa.Ventas.Core.Incentivo.Dominio.Constantes.IncentivosPorAgenciaVentasMesTipoConstantes"/>.
    /// </summary>
    public string Tipo { get; set; } = string.Empty;

    /// <summary>Datos cuando <see cref="Tipo"/> es <c>Ejecutivo</c> (vista tabular por agencia en producto).</summary>
    public IncentivoResumenAgenciaMesDto? ResumenAgencia { get; set; }

    /// <summary>Datos cuando <see cref="Tipo"/> es <c>Agencia</c> (vista por vendedor en producto).</summary>
    public IncentivoVentaRealizadaEjecutivoDto? DetalleEjecutivo { get; set; }
}
