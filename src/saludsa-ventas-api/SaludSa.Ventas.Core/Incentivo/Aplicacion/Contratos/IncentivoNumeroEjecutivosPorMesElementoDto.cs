namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Conteo de vendedores distintos en un mes calendario dentro del rango solicitado (misma regla CUB/Affinity que <see cref="IncentivoResumenAgenciaMesDto.NumeroEjecutivos"/> para ese mes y agencia).
/// </summary>
public class IncentivoNumeroEjecutivosPorMesElementoDto
{
    /// <summary>Primer día del mes (00:00) al que corresponde el conteo.</summary>
    public DateTime PrimerDiaMes { get; set; }

    /// <summary>Etiqueta del mes para columnas (p. ej. «ENE - 2025»), alineada con <see cref="FilaTablaIncentivosPorAgenciaDto.Mes"/>.</summary>
    public string EtiquetaMes { get; set; } = string.Empty;

    /// <summary>Cantidad de <c>IdVendedor</c> distintos con venta validada en ese mes en la agencia.</summary>
    public int NumeroEjecutivos { get; set; }
}
