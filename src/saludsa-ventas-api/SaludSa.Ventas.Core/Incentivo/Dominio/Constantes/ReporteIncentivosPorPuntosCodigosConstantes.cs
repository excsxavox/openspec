namespace SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

/// <summary>
/// Códigos de incentivo soportados por el reporte HTTP/gRPC de incentivos por puntos (parametrización en base de datos).
/// </summary>
public static class ReporteIncentivosPorPuntosCodigosConstantes
{
    /// <summary>Resumen por mes (puntos).</summary>
    public const string ResumenIncentivoPuntos = "ResumenIncentivoPuntos";

    /// <summary>Resumen por mes para exportación (nombre preferido).</summary>
    public const string ResumenIncentivosPuntos = "ResumenIncentivosPuntos";

    /// <summary>Resumen por mes (nombre histórico en configuraciones).</summary>
    public const string ResumenIncentivosInternacional = "ResumenIncentivosInternacional";

    /// <summary>Detalle listado del período (nombre preferido).</summary>
    public const string DetalleIncentivosPuntos = "DetalleIncentivosPuntos";

    /// <summary>Detalle listado del período (nombre histórico).</summary>
    public const string DetalleIncentivosInternacional = "DetalleIncentivosInternacional";

    /// <summary>Detalle para una sola persona (nombre preferido).</summary>
    public const string DetalleIncentivosPuntosPorPersona = "DetalleIncentivosPuntosPorPersona";

    /// <summary>Detalle para una sola persona (nombre histórico).</summary>
    public const string DetalleIncentivosInternacionalPorPersona = "DetalleIncentivosInternacionalPorPersona";

    /// <summary>Mensaje cuando el código no está soportado.</summary>
    public const string MensajeCodigoNoSoportado =
        "El código de incentivo no está soportado. Use uno de: ResumenIncentivoPuntos, ResumenIncentivosPuntos, ResumenIncentivosInternacional, DetalleIncentivosPuntos, DetalleIncentivosInternacional, DetalleIncentivosPuntosPorPersona, DetalleIncentivosInternacionalPorPersona.";
}
