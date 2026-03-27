namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Un renglón de la colección <see cref="FilaTablaIncentivosPorAgenciaDto.Ventas"/> del mes:
/// resumen por agencia o detalle por ejecutivo según el filtro de la consulta.
/// </summary>
public class IncentivoVentasMesLineaDto
{
    /// <summary>
    /// <c>Ejecutivo</c> o <c>Agencia</c> (constantes en
    /// <see cref="SaludSa.Ventas.Core.Incentivo.Dominio.Constantes.IncentivosPorAgenciaVentasMesTipoConstantes"/>).
    /// </summary>
    public string Tipo { get; set; } = string.Empty;

    /// <summary>Datos cuando <see cref="Tipo"/> es agencia (filtro regional/zona sin agencia explícita).</summary>
    public IncentivoResumenAgenciaMesDto? ResumenAgencia { get; set; }

    /// <summary>Datos cuando <see cref="Tipo"/> es ejecutivo (filtro de <c>idLugar</c> o <c>agencia</c> concreta).</summary>
    public IncentivoVentaRealizadaEjecutivoDto? DetalleEjecutivo { get; set; }
}
