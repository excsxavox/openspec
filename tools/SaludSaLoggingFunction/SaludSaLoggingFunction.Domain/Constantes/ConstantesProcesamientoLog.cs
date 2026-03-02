namespace SaludSa.LoggingFunction.Domain.Constantes;

/// <summary>
/// Constantes del dominio para el procesamiento de logs y auditoría (nombres de columnas, valores y configuración).
/// Respeta la arquitectura hexagonal: el dominio define el vocabulario usado por aplicación e infraestructura.
/// </summary>
public static class ConstantesProcesamientoLog
{
    // --- Valores por defecto cuando no hay dato ---
    /// <summary>Valor usado cuando un campo opcional no está disponible.</summary>
    public const string VALOR_POR_DEFECTO_NO_DISPONIBLE = "N/A";

    // --- Tipos de registro en Table Storage ---
    /// <summary>Valor de TipoRegistro para entradas de log operacional.</summary>
    public const string TIPO_REGISTRO_LOG = "log";

    /// <summary>Valor de TipoRegistro para entradas de auditoría (reporte o cambio crítico).</summary>
    public const string TIPO_REGISTRO_AUDITORIA = "auditoria";

    // --- Tipos de evento Event Grid (para estrategias de procesamiento) ---
    /// <summary>Tipo de evento: log operacional.</summary>
    public const string EVENT_TYPE_LOG_OPERACIONAL = "log.operacional";

    /// <summary>Tipo de evento: auditoría de reporte.</summary>
    public const string EVENT_TYPE_AUDITORIA_REPORTE = "auditoria.reporte";

    /// <summary>Tipo de evento: auditoría de cambio crítico.</summary>
    public const string EVENT_TYPE_AUDITORIA_CAMBIO_CRITICO = "auditoria.cambio.critico";

    /// <summary>Tipo de evento: auditoría de API externa.</summary>
    public const string EVENT_TYPE_AUDITORIA_API_EXTERNA = "auditoria.api.externa";

    // --- Nombres de columnas (Table Storage) ---
    /// <summary>Nombre de la columna que indica el tipo de registro (log / auditoria).</summary>
    public const string COLUMNA_TIPO_REGISTRO = "TipoRegistro";

    /// <summary>Nombre de la columna del tipo de evento.</summary>
    public const string COLUMNA_TIPO_EVENTO = "TipoEvento";

    /// <summary>Nombre de la columna del servicio origen.</summary>
    public const string COLUMNA_SERVICIO_ORIGEN = "ServicioOrigen";

    /// <summary>Nombre de la columna del identificador de correlación.</summary>
    public const string COLUMNA_CORRELACION_ID = "CorrelacionId";

    /// <summary>Nombre de la columna de fecha del evento.</summary>
    public const string COLUMNA_FECHA_EVENTO = "FechaEvento";

    /// <summary>Nombre de la columna de usuario.</summary>
    public const string COLUMNA_USUARIO = "Usuario";

    /// <summary>Nombre de la columna de IP del cliente.</summary>
    public const string COLUMNA_IP_CLIENTE = "IpCliente";

    /// <summary>Nombre de la columna de nivel de log.</summary>
    public const string COLUMNA_NIVEL = "Nivel";

    /// <summary>Nombre de la columna de mensaje.</summary>
    public const string COLUMNA_MENSAJE = "Mensaje";

    /// <summary>Nombre de la columna de excepción.</summary>
    public const string COLUMNA_EXCEPCION = "Excepcion";

    /// <summary>Nombre de la columna de stack trace.</summary>
    public const string COLUMNA_STACK_TRACE = "StackTrace";

    /// <summary>Nombre de la columna de propiedades adicionales (JSON).</summary>
    public const string COLUMNA_PROPIEDADES = "Propiedades";

    /// <summary>Nombre de la columna de identificador de compañía.</summary>
    public const string COLUMNA_ID_COMPANIA = "IdCompania";

    /// <summary>Nombre de la columna de perfil.</summary>
    public const string COLUMNA_PERFIL = "Perfil";

    /// <summary>Nombre de la columna de acción.</summary>
    public const string COLUMNA_ACCION = "Accion";

    /// <summary>Nombre de la columna de tipo de reporte.</summary>
    public const string COLUMNA_TIPO_REPORTE = "TipoReporte";

    /// <summary>Nombre de la columna de subreporte.</summary>
    public const string COLUMNA_SUBREPORTE = "Subreporte";

    /// <summary>Nombre de la columna de filtros aplicados.</summary>
    public const string COLUMNA_FILTROS_APLICADOS = "FiltrosAplicados";

    /// <summary>Nombre de la columna de cantidad de registros.</summary>
    public const string COLUMNA_CANTIDAD_REGISTROS = "CantidadRegistros";

    /// <summary>Nombre de la columna de resultado de la operación.</summary>
    public const string COLUMNA_RESULTADO_OPERACION = "ResultadoOperacion";

    /// <summary>Nombre de la columna de mensaje detalle.</summary>
    public const string COLUMNA_MENSAJE_DETALLE = "MensajeDetalle";

    /// <summary>Nombre de la columna de tamaño de archivo en bytes.</summary>
    public const string COLUMNA_TAMANO_ARCHIVO_BYTES = "TamanoArchivoBytes";

    /// <summary>Nombre de la columna de nombre de archivo.</summary>
    public const string COLUMNA_NOMBRE_ARCHIVO = "NombreArchivo";

    /// <summary>Nombre de la columna de entidad (cambio crítico).</summary>
    public const string COLUMNA_ENTIDAD = "Entidad";

    /// <summary>Nombre de la columna de identificador de entidad.</summary>
    public const string COLUMNA_ID_ENTIDAD = "IdEntidad";

    /// <summary>Nombre de la columna de valores antes (cambio crítico).</summary>
    public const string COLUMNA_VALORES_ANTES = "ValoresAntes";

    /// <summary>Nombre de la columna de valores después (cambio crítico).</summary>
    public const string COLUMNA_VALORES_DESPUES = "ValoresDespues";

    // --- Auditoría API externa ---
    /// <summary>Nombre de la API externa consumida.</summary>
    public const string COLUMNA_NOMBRE_API_EXTERNA = "NombreApiExterna";

    /// <summary>URL del request.</summary>
    public const string COLUMNA_URL_REQUEST = "UrlRequest";

    /// <summary>Método HTTP del request.</summary>
    public const string COLUMNA_METODO_HTTP = "MetodoHttp";

    /// <summary>Payload del request.</summary>
    public const string COLUMNA_PAYLOAD_REQUEST = "PayloadRequest";

    /// <summary>Payload del response.</summary>
    public const string COLUMNA_PAYLOAD_RESPONSE = "PayloadResponse";

    /// <summary>Código HTTP del response.</summary>
    public const string COLUMNA_RESULTADO_HTTP = "ResultadoHttp";

    /// <summary>Fecha/hora del request.</summary>
    public const string COLUMNA_FECHA_HORA_REQUEST = "FechaHoraRequest";

    /// <summary>Fecha/hora del response.</summary>
    public const string COLUMNA_FECHA_HORA_RESPONSE = "FechaHoraResponse";

    /// <summary>Indica si la llamada fue exitosa.</summary>
    public const string COLUMNA_EXITO = "Exito";

    /// <summary>Tiempo de respuesta en milisegundos.</summary>
    public const string COLUMNA_TIEMPO_RESPUESTA_MS = "TiempoRespuestaMs";

    // --- Niveles de log (para switch y persistencia) ---
    /// <summary>Nivel de log informativo.</summary>
    public const string NIVEL_INFO = "INFO";

    /// <summary>Nivel de log advertencia.</summary>
    public const string NIVEL_WARNING = "WARNING";

    /// <summary>Nivel de log error.</summary>
    public const string NIVEL_ERROR = "ERROR";

    /// <summary>Nivel de log depuración.</summary>
    public const string NIVEL_DEBUG = "DEBUG";

    // --- Application Insights: prefijo de propiedades personalizadas ---
    /// <summary>Prefijo para propiedades personalizadas en telemetría.</summary>
    public const string PREFIJO_PROPIEDAD_PERSONALIZADA = "CustomProperty_";

    // --- Configuración (claves y valores por defecto) ---
    /// <summary>Clave de configuración del nombre de la tabla.</summary>
    public const string CONFIG_NOMBRE_TABLA = "TableName";

    /// <summary>Clave de configuración para persistir logs en Table Storage.</summary>
    public const string CONFIG_PERSISTIR_LOGS_EN_TABLE_STORAGE = "PersistirLogsEnTableStorage";

    /// <summary>Nombre de tabla por defecto.</summary>
    public const string NOMBRE_TABLA_POR_DEFECTO = "AuditoriaEventos";

    /// <summary>Valor por defecto para configuración booleana de persistencia.</summary>
    public const string CONFIG_VALOR_FALSO = "false";

    // --- Mensajes de log ---
    /// <summary>Plantilla del mensaje de error al procesar log (placeholders: ServicioOrigen, CorrelacionId).</summary>
    public const string MENSAJE_ERROR_PROCESAR_LOG = "Error al procesar log. ServicioOrigen={ServicioOrigen}, CorrelacionId={CorrelacionId}";
}
