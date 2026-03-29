using System.Text.Json;

namespace Reportes.Aplicacion.Contratos;

/// <summary>
/// Filas y columnas del cuerpo de la tabla del libro Excel de detalle internacional.
/// </summary>
/// <param name="ElementosListado">Elementos JSON del listado principal por fila.</param>
/// <param name="ColumnasGrupo">Definición de columnas por grupo de catálogo.</param>
/// <param name="FilasExcel">Filas materializadas para el cuerpo del Excel.</param>
/// <param name="TotalRegistros">Total de registros del listado (metadato de exportación).</param>
public sealed record ParametrosTablaLibroExcelDetalleInternacional(
    IReadOnlyList<JsonElement> ElementosListado,
    IReadOnlyList<ColumnaGrupoCatalogoInternacional> ColumnasGrupo,
    IReadOnlyList<FilaExportacionDetalleIncentivosInternacional> FilasExcel,
    int TotalRegistros);
