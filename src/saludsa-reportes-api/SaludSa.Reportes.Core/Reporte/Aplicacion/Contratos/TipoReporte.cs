using System.Text.Json;
using System.Text.Json.Serialization;
using System.Linq;

namespace Reportes.Aplicacion.Contratos;

/// <summary>
/// Tipos de reportes disponibles para exportación
/// </summary>
public enum TipoReporte
{
    /// <summary>
    /// Reporte de Ventas
    /// </summary>
    Ventas,

    /// <summary>
    /// Reporte Total
    /// </summary>
    Totales,

    /// <summary>
    /// Reporte de Cancelaciones
    /// </summary>
    Cancelaciones,

    /// <summary>
    /// Reporte de Ventas y Desempeño
    /// </summary>
    VentasDesempeno,

    /// <summary>
    /// Reporte de Cuotas Cobradas
    /// </summary>
    CuotasCobradas,

    /// <summary>
    /// Reporte de Alertas - Re-ventas
    /// </summary>
    AlertasReventas,

    /// <summary>
    /// Reporte de Alertas - Cancelaciones Cuota 0 y 1
    /// </summary>
    AlertasCancelacionesCuota01,

    /// <summary>
    /// Reporte de Alertas - Cancelaciones por Vendedor
    /// </summary>
    AlertasCancelacionesVendedor,

    /// <summary>
    /// Reporte de Alertas - Devoluciones
    /// </summary>
    AlertasDevoluciones,

    /// <summary>
    /// Reporte de Movimiento de Agencias
    /// </summary>
    MovimientoAgencias,

    /// <summary>
    /// Reporte de Siniestros
    /// </summary>
    Siniestros,

    /// <summary>
    /// Reporte de Digitalización
    /// </summary>
    Digitalizacion,

    /// <summary>
    /// Reporte de Requerimientos
    /// </summary>
    Requerimientos,

    /// <summary>
    /// Reporte de Detalle de Pagos
    /// </summary>
    DetallePagos,

    /// <summary>
    /// Reporte de Detalle de Pagos Grupales (agregación por producto/plan)
    /// </summary>
    DetallePagosGrupales,

    /// <summary>
    /// Reporte de Liquidación Resumen (cabecera + pagos mensuales + totales devoluciones)
    /// </summary>
    LiquidacionResumen,

    /// <summary>
    /// Reporte de Liquidación Mensual por Producto (sl_rp_liquidacion_mensual_producto)
    /// </summary>
    LiquidacionMensualProducto,

    /// <summary>
    /// Reporte de Liquidación Distribución de Primas (sl_rp_liquidacion_distribucion_primas)
    /// </summary>
    LiquidacionDistribucionPrimas
}

/// <summary>
/// Tipos de reportes de alertas que puede enviar el frontend
/// </summary>
[JsonConverter(typeof(TipoReporteAlertasJsonConverter))]
public enum TipoReporteAlertas
{
    /// <summary>
    /// Re-ventas
    /// </summary>
    Reventas,

    /// <summary>
    /// Cancelaciones Cuota 0 y 1
    /// </summary>
    CancelacionesCuota01,

    /// <summary>
    /// Cancelaciones por Vendedor
    /// </summary>
    CancelacionesVendedor,

    /// <summary>
    /// Devoluciones
    /// </summary>
    Devoluciones
}

/// <summary>
/// Converter personalizado para TipoReporteAlertas que acepta los códigos del catálogo que envía el frontend.
/// Códigos del catálogo: "REVENTAS", "CANCELACIONES_CUOTA_01", "CANCELACIONES_VENDEDOR", "DEVOLUCIONES"
/// También acepta nombres legibles: "Re-ventas", "Cancelaciones Cuota 0 y 1", "Cancelaciones por Vendedor", "Devoluciones"
/// </summary>
public class TipoReporteAlertasJsonConverter : JsonConverter<TipoReporteAlertas>
{
    private static readonly Dictionary<string, TipoReporteAlertas> MapeoValores = new()
    {
        // Re-ventas - Códigos del catálogo (prioridad)
        { "REVENTAS", TipoReporteAlertas.Reventas },
        // Re-ventas - Nombres legibles (compatibilidad)
        { "Re-ventas", TipoReporteAlertas.Reventas },
        { "Reventas", TipoReporteAlertas.Reventas },
        { "reventas", TipoReporteAlertas.Reventas },
        
        // Cancelaciones Cuota 0 y 1 - Códigos del catálogo (prioridad)
        { "CANCELACIONES_CUOTA_01", TipoReporteAlertas.CancelacionesCuota01 },
        // Cancelaciones Cuota 0 y 1 - Nombres legibles (compatibilidad)
        { "Cancelaciones Cuota 0 y 1", TipoReporteAlertas.CancelacionesCuota01 },
        { "CancelacionesCuota01", TipoReporteAlertas.CancelacionesCuota01 },
        { "cancelacionescuota01", TipoReporteAlertas.CancelacionesCuota01 },
        
        // Cancelaciones por Vendedor - Códigos del catálogo (prioridad)
        { "CANCELACIONES_VENDEDOR", TipoReporteAlertas.CancelacionesVendedor },
        // Cancelaciones por Vendedor - Nombres legibles (compatibilidad)
        { "Cancelaciones por Vendedor", TipoReporteAlertas.CancelacionesVendedor },
        { "CancelacionesVendedor", TipoReporteAlertas.CancelacionesVendedor },
        { "cancelacionesvendedor", TipoReporteAlertas.CancelacionesVendedor },
        
        // Devoluciones - Códigos del catálogo (prioridad)
        { "DEVOLUCIONES", TipoReporteAlertas.Devoluciones },
        // Devoluciones - Nombres legibles (compatibilidad)
        { "Devoluciones", TipoReporteAlertas.Devoluciones },
        { "devoluciones", TipoReporteAlertas.Devoluciones }
    };

    public override TipoReporteAlertas Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            var stringValue = reader.GetString();
            if (string.IsNullOrWhiteSpace(stringValue))
            {
                throw new JsonException("El valor de TipoReporteAlertas no puede estar vacío");
            }

            // Buscar con comparación case-insensitive
            var comparer = StringComparer.OrdinalIgnoreCase;
            var entrada = MapeoValores.FirstOrDefault(kvp => comparer.Equals(kvp.Key, stringValue));
            
            if (!string.IsNullOrEmpty(entrada.Key))
            {
                return entrada.Value;
            }

            throw new JsonException(
                $"Valor '{stringValue}' no es válido para TipoReporteAlertas. " +
                $"Códigos válidos del catálogo: 'REVENTAS', 'CANCELACIONES_CUOTA_01', 'CANCELACIONES_VENDEDOR', 'DEVOLUCIONES'. " +
                $"También se aceptan nombres: 'Re-ventas', 'Cancelaciones Cuota 0 y 1', 'Cancelaciones por Vendedor', 'Devoluciones'");
        }

        throw new JsonException($"Token tipo '{reader.TokenType}' no es válido para TipoReporteAlertas. Se espera un string.");
    }

    public override void Write(Utf8JsonWriter writer, TipoReporteAlertas value, JsonSerializerOptions options)
    {
        var nombre = value switch
        {
            TipoReporteAlertas.Reventas => "Re-ventas",
            TipoReporteAlertas.CancelacionesCuota01 => "Cancelaciones Cuota 0 y 1",
            TipoReporteAlertas.CancelacionesVendedor => "Cancelaciones por Vendedor",
            TipoReporteAlertas.Devoluciones => "Devoluciones",
            _ => value.ToString()
        };
        writer.WriteStringValue(nombre);
    }
}


