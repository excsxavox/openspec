namespace SaludSa.Digitalizacion.Core.Aplicacion.Contratos;

/// <summary>
/// DTO para búsqueda de registros de digitalización
/// </summary>
public record BuscarRegistrosSolicitud(
    DateTime? FechaDesde,
    DateTime? FechaHasta,
    string? IdentificacionCliente,
    Guid? IdSponsor,
    string? Producto,
    Guid? IdRegion,
    string? CodigoEscaneado, // Código de digitalización (Escaneados)
    string? Estado,
    int Pagina = 1,
    int TamañoPagina = 20
);

/// <summary>
/// DTO de respuesta para un registro de digitalización (según campos de la UI)
/// </summary>
public record RegistroDigitalizacionDto(
    Guid IdRegistro,
    string? Producto,
    DateTime? FechaVenta,
    string? IdentificacionAsesor,
    string? NombreAsesor,
    string? IdentificacionCliente,
    string? NombreCliente,
    string? Certificado, // NumCertificado
    string Estado,
    string? Escaneado, // CodigoDigitalizacion
    int NumeroArchivos
);

/// <summary>
/// DTO de respuesta para búsqueda paginada
/// </summary>
public record BuscarRegistrosRespuesta(
    List<RegistroDigitalizacionDto> Datos,
    int TotalRegistros,
    int Pagina,
    int TamañoPagina,
    int TotalPaginas
);

/// <summary>
/// DTO para cargar documentos
/// </summary>
public record CargarDocumentosSolicitud(
    Guid IdRegistro
);

/// <summary>
/// DTO de respuesta para documento cargado
/// </summary>
public record DocumentoCargadoDto(
    Guid IdDocumento,
    string NombreArchivo,
    DateTime FechaCarga,
    long TamañoBytes,
    string Extension
);

/// <summary>
/// DTO de respuesta para carga de documentos
/// </summary>
public record CargarDocumentosRespuesta(
    List<DocumentoCargadoDto> Documentos,
    int TotalArchivosRegistro
);

/// <summary>
/// DTO de respuesta para listar documentos
/// </summary>
public record DocumentoDto(
    Guid IdDocumento,
    string NombreArchivo,
    DateTime FechaCarga,
    long TamañoBytes,
    string Extension,
    string TipoMime
);

/// <summary>
/// DTO de respuesta para listar documentos de un registro
/// </summary>
public record ListarDocumentosRespuesta(
    List<DocumentoDto> Documentos
);

/// <summary>
/// DTO para eliminar documentos
/// </summary>
public record EliminarDocumentosSolicitud(
    List<Guid> IdsDocumentos
);

/// <summary>
/// DTO de respuesta para eliminación
/// </summary>
public record EliminarDocumentosRespuesta(
    int DocumentosEliminados,
    int TotalArchivosRegistro
);
