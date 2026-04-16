namespace SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

/// <summary>
/// Valores de IdAffinity que enrutan el flujo de consulta de incentivos por agencia.
/// </summary>
public static class IncentivosPorAgenciaIdAffinityConstantes
{
    /// <summary>
    /// Cliente cuyo cálculo y tabla usan la cadena histórica (zonificación región/zona/agencia, CUB, parametrización internacional).
    /// </summary>
    public const int ID_AFFINITY_CLIENTE_FLUJO_TABLA_INCENTIVOS_INTERNACIONAL = 9;
}
