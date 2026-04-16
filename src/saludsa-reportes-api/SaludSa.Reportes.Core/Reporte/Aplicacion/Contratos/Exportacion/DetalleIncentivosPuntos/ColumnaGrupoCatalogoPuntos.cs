namespace Reportes.Aplicacion.Contratos;

/// <summary>
/// Definición de una columna de producto o grupo según el arreglo de referencias de catálogo en el JSON de detalle por persona (<c>referenciasCatalogo</c> o <c>referenciasCatalogoInternacional</c> en payload Ventas).
/// </summary>
public sealed class ColumnaGrupoCatalogoPuntos
{
    /// <summary>Inicializa la columna de catálogo.</summary>
    /// <param name="idCatalogo">
    /// Identificador según el tipo de referencia: <c>idGrupoProducto</c> (catálogo grupo) o <c>idProducto</c> (exclusión Familia / Plus).
    /// </param>
    /// <param name="tituloGrupo">Texto del encabezado fusionado del bloque (campo <c>nombre</c> de la referencia).</param>
    /// <param name="tituloSeccionExportacion">
    /// Título de sección opcional en la primera fila del encabezado (p. ej. ventas propias del gerente frente a ventas de agencia).
    /// </param>
    /// <param name="esDetalleVentasLugaresGerencia">
    /// Si es <c>true</c>, las métricas se leen de <c>detallePorPlanVentasLugaresGerencia</c> en lugar de <c>detallePorPlan</c>.
    /// </param>
    /// <param name="multiplicadorPuntosParaEtiqueta">
    /// Factor mostrado en la subcolumna de puntos (p. ej. 2 para «Puntos (x2 pt)»), alineado con la parametrización del incentivo.
    /// </param>
    /// <param name="esCoincidenciaPorIdProducto">
    /// Si es <c>true</c>, la columna corresponde a <c>INTERNACIONAL_GRUPO3_EXCLUIR_AGRUPACION_POR_PLAN</c> (o <c>AGRUPACION_POR_PRODUCTO</c> en API Ventas) y se cruza con <c>idProducto</c> del plan.
    /// </param>
    /// <param name="multiplicadorFijadoPorReferenciasCatalogo">
    /// Si es <c>true</c>, <paramref name="multiplicadorPuntosParaEtiqueta"/> viene de <c>multiplicador</c> o <c>calculoExtra</c> en el JSON de <c>referenciasCatalogo</c> y no se infiere desde <c>detallePorPlan</c>.
    /// </param>
    public ColumnaGrupoCatalogoPuntos(
        string idCatalogo,
        string tituloGrupo,
        string? tituloSeccionExportacion = null,
        bool esDetalleVentasLugaresGerencia = false,
        int multiplicadorPuntosParaEtiqueta = 1,
        bool esCoincidenciaPorIdProducto = false,
        bool multiplicadorFijadoPorReferenciasCatalogo = false)
    {
        IdCatalogo = idCatalogo;
        TituloGrupo = tituloGrupo;
        TituloSeccionExportacion = tituloSeccionExportacion;
        EsDetalleVentasLugaresGerencia = esDetalleVentasLugaresGerencia;
        MultiplicadorPuntosParaEtiqueta = multiplicadorPuntosParaEtiqueta < 1 ? 1 : multiplicadorPuntosParaEtiqueta;
        EsCoincidenciaPorIdProducto = esCoincidenciaPorIdProducto;
        MultiplicadorFijadoPorReferenciasCatalogo = multiplicadorFijadoPorReferenciasCatalogo;
    }

    /// <summary>Identificador de catálogo: grupo de producto o producto según <see cref="EsCoincidenciaPorIdProducto"/>.</summary>
    public string IdCatalogo { get; }

    /// <summary>Texto del encabezado fusionado del bloque.</summary>
    public string TituloGrupo { get; }

    /// <summary>Título de sección en la primera fila del Excel cuando aplica informe por gerente; <c>null</c> si no hay sección.</summary>
    public string? TituloSeccionExportacion { get; }

    /// <summary>Indica si las celdas de métricas provienen del detalle por lugares de gerencia.</summary>
    public bool EsDetalleVentasLugaresGerencia { get; }

    /// <summary>Multiplicador unitario reflejado en la cabecera de la columna de puntos.</summary>
    public int MultiplicadorPuntosParaEtiqueta { get; }

    /// <summary>
    /// Indica si <see cref="IdCatalogo"/> debe igualarse a <c>idProducto</c> en <c>detallePorPlan</c> (referencias de exclusión Grupo 3).
    /// </summary>
    public bool EsCoincidenciaPorIdProducto { get; }

    /// <summary>
    /// Indica si el multiplicador proviene del JSON de la referencia (<c>multiplicador</c> o <c>calculoExtra</c>), sin inferirlo desde <c>detallePorPlan</c>.
    /// </summary>
    public bool MultiplicadorFijadoPorReferenciasCatalogo { get; }
}
