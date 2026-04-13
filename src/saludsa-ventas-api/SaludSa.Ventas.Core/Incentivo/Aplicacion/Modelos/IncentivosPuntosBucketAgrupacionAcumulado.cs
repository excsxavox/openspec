using System.Globalization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Modelos;

/// <summary>
/// Acumulador por fila de parámetro <c>AGRUPACION</c> para el detalle de puntos por vendedor.
/// </summary>
public sealed class IncentivosPuntosBucketAgrupacionAcumulado
{
    /// <summary>
    /// Inicializa el bucket a partir de la fila de catálogo de agrupación.
    /// </summary>
    public IncentivosPuntosBucketAgrupacionAcumulado(ParametroIncentivoDto filaAgrupacion)
    {
        ArgumentNullException.ThrowIfNull(filaAgrupacion);
        IdParametroIncentivo = filaAgrupacion.Id;
        TipoParametroAgrupacion = filaAgrupacion.TipoParametro ?? string.Empty;
        var idRef = int.TryParse(
            (filaAgrupacion.Parametro ?? string.Empty).Trim(),
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out var id)
            ? id
            : 0;
        IdReferenciaCatalogo = idRef;
        NombreAgrupacion = !string.IsNullOrWhiteSpace(filaAgrupacion.Valor)
            ? filaAgrupacion.Valor.Trim()
            : (filaAgrupacion.Descripcion ?? string.Empty).Trim();
    }

    /// <summary>Identificador de <c>IncentivoParametros</c>.</summary>
    public Guid IdParametroIncentivo { get; }

    /// <summary><c>AGRUPACION_POR_PRODUCTO</c> o <c>AGRUPACION_POR_GRUPO_PRODUCTO</c>.</summary>
    public string TipoParametroAgrupacion { get; }

    /// <summary>Valor numérico de la columna <c>Parametro</c> (id de producto o de grupo).</summary>
    public int IdReferenciaCatalogo { get; }

    /// <summary>Nombre para mostrar (<c>Valor</c> o <c>Descripcion</c>).</summary>
    public string NombreAgrupacion { get; set; }

    /// <summary>Conteo de ventas nuevas cobradas.</summary>
    public int VentasNuevasCobradas { get; set; }

    /// <summary>Upgrades cobrados imputados al mes de la venta.</summary>
    public int UpgradesMesActualCobradas { get; set; }

    /// <summary>Upgrades de ventas anteriores cobrados en el período.</summary>
    public int UpgradesMesesAnterioresCobradas { get; set; }

    /// <summary>Upgrades cobrados y digitalizados.</summary>
    public int UpgradesCobradasDigitalizadas { get; set; }

    /// <summary>Ventas nuevas (no upgrade) con cobro en el período y fecha de venta anterior al mes del informe.</summary>
    public int VentasNuevasMesesAnterioresCobradas { get; set; }

    /// <summary>Ventas nuevas cobradas en el período y digitalizadas.</summary>
    public int VentasNuevasCobradasDigitalizadas { get; set; }

    /// <summary>Puntos por ventas nuevas.</summary>
    public decimal PuntosGanadosVentas { get; set; }

    /// <summary>Puntos por upgrades.</summary>
    public decimal PuntosGanadosUpgrades { get; set; }

    /// <summary>Suma de puntos digitalizados del bucket.</summary>
    public decimal TotalPuntosDigitalizadosPlan { get; set; }

    /// <summary>
    /// Para buckets <c>AGRUPACION_POR_PRODUCTO</c>, <c>IdGrupoProducto</c> de la primera venta acumulada (distinto de cero),
    /// para que consumidores (p. ej. exportación por catálogo de grupos) puedan enlazar la fila con columnas de grupo.
    /// </summary>
    public int? IdGrupoProductoDesdeVentas { get; set; }

    /// <summary>Construye el DTO de detalle alineado con el contrato existente por plan.</summary>
    public IncentivosPuntosDetallePlanDto ToDto()
    {
        var esGrupo = string.Equals(
            TipoParametroAgrupacion,
            IncentivosPuntosParametrizacionConstantes.TipoParametroAgrupacionPorGrupoProducto,
            StringComparison.OrdinalIgnoreCase);

        return new IncentivosPuntosDetallePlanDto
        {
            IdPlan = 0,
            IdGrupoProducto = esGrupo ? IdReferenciaCatalogo : IdGrupoProductoDesdeVentas,
            IdProducto = esGrupo ? null : IdReferenciaCatalogo,
            EsAgregacionPorGrupoProducto = esGrupo,
            IdParametroAgrupacion = IdParametroIncentivo,
            NombreProductoParametrizado = string.IsNullOrEmpty(NombreAgrupacion) ? null : NombreAgrupacion,
            VentasNuevasCobradas = VentasNuevasCobradas,
            UpgradesMesActualCobradas = UpgradesMesActualCobradas,
            UpgradesMesesAnterioresCobradas = UpgradesMesesAnterioresCobradas,
            UpgradesCobradasDigitalizadas = UpgradesCobradasDigitalizadas,
            VentasCobradasMesesAnteriores = VentasNuevasMesesAnterioresCobradas + UpgradesMesesAnterioresCobradas,
            VentasCobradasDigitalizadas = VentasNuevasCobradasDigitalizadas + UpgradesCobradasDigitalizadas,
            PuntosGanadosVentas = PuntosGanadosVentas,
            PuntosGanadosUpgrades = PuntosGanadosUpgrades,
            PuntosGanadosPlan = PuntosGanadosVentas + PuntosGanadosUpgrades,
            TotalPuntosDigitalizadosPlan = TotalPuntosDigitalizadosPlan
        };
    }
}
