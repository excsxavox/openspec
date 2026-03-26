namespace SaludSa.Compartido.Logging.Abstractions;

/// <summary>
/// Evento de auditoría para consultas y exportaciones de reportes.
/// Registra: Usuario, fecha y hora, subreporte, filtros aplicados, cantidad de registros, resultado de la operación.
/// </summary>
public class ReporteEvento : AuditoriaEventoBase
{
    /// <summary>
    /// Tipo de reporte (ej: "Alertas", "Ventas", "Cancelaciones", etc.)
    /// </summary>
    public string TipoReporte { get; set; } = default!;
    
    /// <summary>
    /// Subreporte específico (ej: "Reventas", "CancelacionesCuota01", "CancelacionesVendedor", "Devoluciones", etc.)
    /// </summary>
    public string? Subreporte { get; set; }
    
    /// <summary>
    /// Acción realizada: "Consultar" o "Exportar"
    /// </summary>
    public string Accion { get; set; } = default!;
    
    /// <summary>
    /// Filtros aplicados en formato JSON
    /// </summary>
    public string? FiltrosAplicados { get; set; }
    
    /// <summary>
    /// Cantidad de registros obtenidos (consultas) o exportados (exportaciones)
    /// </summary>
    public int? CantidadRegistros { get; set; }
    
    /// <summary>
    /// Resultado de la operación: "Exitoso", "Error", "ValidacionFallida"
    /// </summary>
    public string ResultadoOperacion { get; set; } = default!;
    
    /// <summary>
    /// Mensaje de error o detalle adicional (opcional)
    /// </summary>
    public string? MensajeDetalle { get; set; }
    
    /// <summary>
    /// Tamano del archivo exportado en bytes (solo para exportaciones)
    /// </summary>
    public long? TamanoArchivoBytes { get; set; }
    
    /// <summary>
    /// Nombre del archivo exportado (solo para exportaciones)
    /// </summary>
    public string? NombreArchivo { get; set; }

    public ReporteEvento()
    {
        TipoEvento = "auditoria.reporte";
    }
}
