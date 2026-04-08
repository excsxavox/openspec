namespace SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

/// <summary>
/// Valores por defecto para parametrización de incentivos por puntos (mapas IdPlan → puntos).
/// </summary>
public static class IncentivosPuntosParametrizacionConstantes
{
    /// <summary>
    /// Si el cliente no envía <c>CodigoIncentivoParametros</c>, se usan los mismos parámetros que incentivos por agencia
    /// (presupuesto por plan y upgrade), alineado al plan técnico de puntos en Ventas.
    /// </summary>
    public const string CodigoIncentivoParametrosPorDefecto = "ResumenIncentivoPuntos";
}
