namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Constantes;

/// <summary>
/// Cadenas fijas para claves de caché Redis de consultas de incentivos por puntos y propiedades de log asociadas.
/// </summary>
public static class IncentivosPuntosCacheConstantes
{
    /// <summary>Prefijo de clave Redis para listas por tramo mensual (antes de paginar / agrupar entre meses).</summary>
    public const string PrefijoClaveRedisListaMes = "nexsa:ventas:incentivos-puntos:lista-mes:v2";

    /// <summary>Sufijo de operación (lista mensual desde <c>ObtenerResumenPorMesAsync</c>).</summary>
    public const string SufijoResumenPorMes = "resumen-por-mes";

    /// <summary>Sufijo de operación (lista mensual desde <c>ObtenerDetalleListadoAsync</c>; incluye detalle por persona).</summary>
    public const string SufijoDetalleListado = "detalle-listado";

    /// <summary>Nombre de propiedad en diccionarios de log para la clave de caché.</summary>
    public const string NombrePropiedadLogClave = "ClaveIncentivosPuntosCache";
}
