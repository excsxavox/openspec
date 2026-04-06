namespace SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

/// <summary>
/// Constantes del resumen mensual de incentivos en el modelo por ventas (frente al modelo por puntos).
/// </summary>
public static class ResumenIncentivosVentasMensualConstantes
{
    /// <summary>Código de incentivo por defecto para leer parámetros de planes titular.</summary>
    public const string CodigoIncentivoParametrosPorDefecto = "ResumenIncentivosVentas";

    /// <summary>Clave de parámetro API: id numérico del plan titular solo.</summary>
    public const string ParametroIdPlanTitularSolo = "IdPlanTitularSolo";

    /// <summary>Clave de parámetro API: id numérico del plan titular + familia.</summary>
    public const string ParametroIdPlanTitularFamilia = "IdPlanTitularFamilia";

    /// <summary>Separador entre nombres cuando un usuario tiene varios lugares en el mes.</summary>
    public const string SeparadorTextoMultiLugar = " | ";
}
