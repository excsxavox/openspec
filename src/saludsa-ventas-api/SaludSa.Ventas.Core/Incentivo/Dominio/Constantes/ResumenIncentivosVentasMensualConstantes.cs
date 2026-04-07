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

    /// <summary>Tipo de fila en <c>IncentivoParametros</c> para ids de plan Hunter (titular solo / familia).</summary>
    public const string TipoParametroIncentivoPlanesHunter = "PLANES_HUNTER";

    /// <summary>Tipo de fila en <c>IncentivoParametros</c> para tramos de comisión parametrizados.</summary>
    public const string TipoParametroIncentivoRegla = "REGLA";

    /// <summary><see cref="ParametroIncentivoDto.TipoParametro"/> de tramos Hunter (rango de ventas por plan).</summary>
    public const string TipoParametroComisionRangoHunterVentas = "COMISION_RANGO_HUNTER_VENTAS";

    /// <summary>Valor de <see cref="ParametroIncentivoDto.TipoParametro"/> para filas de comisión ejecutivo enviadas al motor de reglas.</summary>
    public const string TipoParametroComisionEjecutivoMotor = "COMISION_EJECUTIVO";

    /// <summary>Clave en el JSON de resultado del motor para el monto de comisión.</summary>
    public const string ClaveJsonResultadoMotorComision = "comision";

    /// <summary>Única clave en <c>parametrosRegla</c> al invocar el motor por plan (cantidad de ventas del plan evaluado).</summary>
    public const string ClaveJsonParametroReglaVentasMotor = "ventas";

    /// <summary>Fragmento en <c>Parametro</c> de tramos REGLA que identifica plan titular solo (p. ej. ComisionVentasHunter.TitularSolo.Tramo01).</summary>
    public const string FragmentoParametroComisionTitularSolo = "TitularSolo";

    /// <summary>Fragmento en <c>Parametro</c> de tramos REGLA que identifica plan titular + familia.</summary>
    public const string FragmentoParametroComisionTitularFamilia = "TitularFamilia";

    /// <summary>Prefijo típico en <c>Parametro</c> de tramos de comisión Hunter en scripts de carga.</summary>
    public const string PrefijoParametroComisionVentasHunter = "ComisionVentasHunter";
}
