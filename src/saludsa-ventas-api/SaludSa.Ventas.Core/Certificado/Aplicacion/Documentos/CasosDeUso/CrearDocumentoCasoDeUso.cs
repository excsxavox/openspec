using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;

/// <summary>
/// Caso de uso para crear un nuevo documento
/// </summary>
public class CrearDocumentoCasoDeUso
{
    private const string CodigoCatalogoTipoDocumento = "TIPO_DOCUMENTO";
    private const string CodigoVariableTipoDocumentoCertificado = "CERTIFICADO";
    private const string CodigoCatalogoEstadoDocumento = "ESTADO_DOCUMENTO";
    private const string CodigoVariableEstadoDocumentoGenerado = "GENERADO";

    private readonly IDocumentoRepositorio _repositorio;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IActualizarNumeroCertificadoReportesServicio _actualizarNumeroCertificadoServicio;
    private readonly IServicioBlobStorage _servicioBlobStorage;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly IObtenerNombreArchivoDigitalizacionServicio _obtenerNombreArchivoDigitalizacionServicio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso con sus dependencias.
    /// </summary>
    /// <param name="repositorio">Repositorio de documentos.</param>
    /// <param name="ventaRepositorio">Repositorio de ventas.</param>
    /// <param name="actualizarNumeroCertificadoServicio">Servicio para actualizar numero de certificado en reportes.</param>
    /// <param name="servicioBlobStorage">Servicio de almacenamiento blob.</param>
    /// <param name="servicioCatalogos">Servicio de catálogos para resolver ids de TIPO_DOCUMENTO y ESTADO_DOCUMENTO.</param>
    /// <param name="obtenerNombreArchivoDigitalizacionServicio">Servicio para obtener nombre de archivo de digitalizacion.</param>
    /// <param name="loggerEventGrid">Logger para Event Grid (errores).</param>
    public CrearDocumentoCasoDeUso(
        IDocumentoRepositorio repositorio,
        IVentaRepositorio ventaRepositorio,
        IActualizarNumeroCertificadoReportesServicio actualizarNumeroCertificadoServicio,
        IServicioBlobStorage servicioBlobStorage,
        IServicioCatalogos servicioCatalogos,
        IObtenerNombreArchivoDigitalizacionServicio obtenerNombreArchivoDigitalizacionServicio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _actualizarNumeroCertificadoServicio = actualizarNumeroCertificadoServicio ?? throw new ArgumentNullException(nameof(actualizarNumeroCertificadoServicio));
        _servicioBlobStorage = servicioBlobStorage ?? throw new ArgumentNullException(nameof(servicioBlobStorage));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _obtenerNombreArchivoDigitalizacionServicio = obtenerNombreArchivoDigitalizacionServicio ?? throw new ArgumentNullException(nameof(obtenerNombreArchivoDigitalizacionServicio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la creación de un nuevo documento
    /// </summary>
    public async Task<Resultado<CrearDocumentoResponse>> EjecutarAsync(
        CrearDocumentoRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var validacionResultado = ValidarRequest(request);
            if (validacionResultado != null)
            {
                return validacionResultado;
            }

            var venta = await _ventaRepositorio.ObtenerPorIdAsync(request.IdVentas, cancellationToken);
            if (venta == null)
            {
                return Resultado<CrearDocumentoResponse>.Fallo($"No se encontró la venta con ID {request.IdVentas}");
            }

            var idCatTipoDocumento = await _servicioCatalogos.ObtenerIdCatalogoDetallePorCodigoVariableAsync(
                CodigoCatalogoTipoDocumento,
                CodigoVariableTipoDocumentoCertificado,
                cancellationToken);
            if (string.IsNullOrWhiteSpace(idCatTipoDocumento))
            {
                return Resultado<CrearDocumentoResponse>.Fallo(
                    $"No se encontró el tipo de documento '{CodigoVariableTipoDocumentoCertificado}' en el catálogo '{CodigoCatalogoTipoDocumento}'");
            }

            var idCatEstadoDocumento = await _servicioCatalogos.ObtenerIdCatalogoDetallePorCodigoVariableAsync(
                CodigoCatalogoEstadoDocumento,
                CodigoVariableEstadoDocumentoGenerado,
                cancellationToken);
            if (string.IsNullOrWhiteSpace(idCatEstadoDocumento))
            {
                return Resultado<CrearDocumentoResponse>.Fallo(
                    $"No se encontró el estado '{CodigoVariableEstadoDocumentoGenerado}' en el catálogo '{CodigoCatalogoEstadoDocumento}'");
            }

            string? codigoDigitalizacion;
            if (venta.IdContratoAffinity.HasValue && venta.IdContratoAffinity.Value >= int.MinValue && venta.IdContratoAffinity.Value <= int.MaxValue)
            {
                codigoDigitalizacion = await ObtenerCodigoDigitalizacionDesdeGrpcAsync(venta.IdContratoAffinity, cancellationToken);
                if (string.IsNullOrWhiteSpace(codigoDigitalizacion))
                {
                    return Resultado<CrearDocumentoResponse>.Fallo(
                        $"No se pudo obtener el nombre del archivo de digitalización (getFileName) para el contrato {venta.IdContratoAffinity.Value}. Verifique el servicio de Conexión Externa.");
                }
            }
            else
            {
                codigoDigitalizacion = request.CodigoDigitalizacion;
            }

            var requestEnriquecido = request with
            {
                IdCatTipoDocumento = idCatTipoDocumento,
                IdCatEstadoDocumento = idCatEstadoDocumento,
                CodigoDigitalizacion = codigoDigitalizacion
            };

            var urlRepositorioResultado = await ObtenerUrlRepositorioAsync(requestEnriquecido, cancellationToken);
            if (urlRepositorioResultado.EsFallido)
            {
                return Resultado<CrearDocumentoResponse>.Fallo(urlRepositorioResultado.Error);
            }

            if (string.IsNullOrWhiteSpace(urlRepositorioResultado.Valor))
            {
                return Resultado<CrearDocumentoResponse>.Fallo("No se pudo obtener la URL del repositorio");
            }

            var documento = CrearEntidadDocumento(requestEnriquecido, urlRepositorioResultado.Valor, usuarioAuditoria);
            var documentoGuardado = await _repositorio.CrearAsync(documento, cancellationToken);

            await ActualizarNumeroCertificadoSiEsNecesarioAsync(documentoGuardado, cancellationToken);

            var documentoDto = MapearADocumentoDto(documentoGuardado);
            var response = new CrearDocumentoResponse(Documento: documentoDto);

            var nombreArchivoDigitalizacion = await ObtenerNombreArchivoDigitalizacionSiAplicaAsync(
                request.IdVentas,
                cancellationToken);
            if (nombreArchivoDigitalizacion != null)
            {
                response = response with { NombreArchivoDigitalizacion = nombreArchivoDigitalizacion };
            }

            return Resultado<CrearDocumentoResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al crear documento", ex);
            return Resultado<CrearDocumentoResponse>.Fallo("Error al crear documento.");
        }
    }

    /// <summary>
    /// Valida los datos básicos del request
    /// </summary>
    private static Resultado<CrearDocumentoResponse>? ValidarRequest(CrearDocumentoRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.NombreArchivo))
        {
            return Resultado<CrearDocumentoResponse>.Fallo("El nombre del archivo es requerido");
        }

        if (request.Tamanio <= 0)
        {
            return Resultado<CrearDocumentoResponse>.Fallo("El tamaño del archivo debe ser mayor a cero");
        }

        return null;
    }

    /// <summary>
    /// Obtiene la URL del repositorio, subiendo el archivo si es necesario
    /// </summary>
    private async Task<Resultado<string>> ObtenerUrlRepositorioAsync(
        CrearDocumentoRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.Repositorio))
        {
            return Resultado<string>.Exito(request.Repositorio);
        }

        if (request.ContenidoArchivo == null || request.ContenidoArchivo.Length == 0)
        {
            return Resultado<string>.Fallo("El repositorio (URL) o el contenido del archivo es requerido");
        }

        var urlRepositorio = await _servicioBlobStorage.SubirCertificadoPdfAsync(
            request.ContenidoArchivo,
            request.NombreArchivo,
            request.IdVentas,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(urlRepositorio))
        {
            return Resultado<string>.Fallo("No se pudo subir el archivo a blob storage");
        }

        return Resultado<string>.Exito(urlRepositorio);
    }

    /// <summary>
    /// Crea la entidad Documento desde el request
    /// </summary>
    private static Documento CrearEntidadDocumento(
        CrearDocumentoRequest request,
        string urlRepositorio,
        string usuarioAuditoria)
    {
        var documento = new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = request.IdVentas,
            IdCatTipoDocumento = request.IdCatTipoDocumento,
            NumeroCertificado = request.NumeroCertificado,
            Repositorio = urlRepositorio,
            NombreArchivo = request.NombreArchivo,
            Extension = request.Extension,
            Tamanio = request.Tamanio,
            IdCatEstadoDocumento = request.IdCatEstadoDocumento,
            IdGeneradoPorUsuario = request.IdGeneradoPorUsuario,
            FechaGeneracion = request.FechaGeneracion,
            ReferenciaExterna = request.ReferenciaExterna,
            IdContratoAffinity = request.IdContratoAffinity,
            CodigoDigitalizacion = request.CodigoDigitalizacion
        };
        documento.MarcarCreacion(usuarioAuditoria);
        return documento;
    }

    /// <summary>
    /// Actualiza el número de certificado en tablas de reportes si es necesario
    /// </summary>
    private async Task ActualizarNumeroCertificadoSiEsNecesarioAsync(
        Documento documentoGuardado,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(documentoGuardado.NumeroCertificado))
        {
            return;
        }

        try
        {
            await _actualizarNumeroCertificadoServicio.ActualizarNumeroCertificadoAsync(
                documentoGuardado.IdVentas,
                documentoGuardado.NumeroCertificado,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al actualizar numero de certificado en reportes; se continua sin afectar la creacion del documento", ex);
        }
    }

    /// <summary>
    /// Obtiene el código de digitalización (nombre del archivo) vía gRPC para almacenar en CodigoDigitalizacion.
    /// </summary>
    private async Task<string?> ObtenerCodigoDigitalizacionDesdeGrpcAsync(
        long? idContratoAffinity,
        CancellationToken cancellationToken)
    {
        if (idContratoAffinity == null || idContratoAffinity.Value < int.MinValue || idContratoAffinity.Value > int.MaxValue)
        {
            return null;
        }

        try
        {
            return await _obtenerNombreArchivoDigitalizacionServicio.ObtenerNombreArchivoAsync(
                (int)idContratoAffinity.Value,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener nombre de archivo de digitalizacion; se continua sin CodigoDigitalizacion", ex);
            return null;
        }
    }

    /// <summary>
    /// Obtiene el nombre de archivo de digitalización si la venta tiene IdContratoAffinity y el servicio externo lo devuelve.
    /// </summary>
    private async Task<string?> ObtenerNombreArchivoDigitalizacionSiAplicaAsync(
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        var venta = await _ventaRepositorio.ObtenerPorIdAsync(idVentas, cancellationToken);
        if (venta?.IdContratoAffinity == null)
        {
            return null;
        }

        var valor = venta.IdContratoAffinity.Value;
        if (valor < int.MinValue || valor > int.MaxValue)
        {
            return null;
        }

        try
        {
            return await _obtenerNombreArchivoDigitalizacionServicio.ObtenerNombreArchivoAsync(
                (int)valor,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener nombre de archivo de digitalizacion; se continua sin el nombre", ex);
            return null;
        }
    }

    /// <summary>
    /// Mapea la entidad Documento a DocumentoDto
    /// </summary>
    private static DocumentoDto MapearADocumentoDto(Documento documento)
    {
        return new DocumentoDto(
            IdDocumentos: documento.IdDocumentos,
            IdVentas: documento.IdVentas,
            IdCatTipoDocumento: documento.IdCatTipoDocumento,
            NumeroCertificado: documento.NumeroCertificado,
            Repositorio: documento.Repositorio,
            NombreArchivo: documento.NombreArchivo,
            Extension: documento.Extension,
            Tamanio: documento.Tamanio,
            IdCatEstadoDocumento: documento.IdCatEstadoDocumento,
            IdGeneradoPorUsuario: documento.IdGeneradoPorUsuario,
            FechaGeneracion: documento.FechaGeneracion,
            ReferenciaExterna: documento.ReferenciaExterna,
            IdContratoAffinity: documento.IdContratoAffinity,
            CodigoDigitalizacion: documento.CodigoDigitalizacion,
            Activo: documento.Activo,
            FechaCreacion: documento.FechaCreacion,
            FechaModificacion: documento.FechaModificacion,
            FechaEliminacion: documento.FechaEliminacion,
            UsuarioCreacion: documento.UsuarioCreacion,
            UsuarioModificacion: documento.UsuarioModificacion,
            UsuarioEliminacion: documento.UsuarioEliminacion);
    }
}
