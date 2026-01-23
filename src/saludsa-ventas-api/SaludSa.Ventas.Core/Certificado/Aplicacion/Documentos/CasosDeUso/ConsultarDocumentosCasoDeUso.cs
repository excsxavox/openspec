using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;

/// <summary>
/// Caso de uso para consultar documentos con filtros y paginación opcional
/// </summary>
public class ConsultarDocumentosCasoDeUso
{
    private readonly IDocumentoRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarDocumentosCasoDeUso(
        IDocumentoRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de documentos. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<DocumentoDto>> EjecutarAsync(
        ConsultarDocumentosRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        // Convertir request a filtros del repositorio
        var filtros = new ConsultarDocumentosFiltros(
            IdVentas: request.IdVentas,
            IdCatTipoDocumento: request.IdCatTipoDocumento,
            IdCatEstadoDocumento: request.IdCatEstadoDocumento,
            NumeroCertificado: request.NumeroCertificado,
            IdGeneradoPorUsuario: request.IdGeneradoPorUsuario,
            FechaGeneracionDesde: request.FechaGeneracionDesde,
            FechaGeneracionHasta: request.FechaGeneracionHasta);

        var configuracionConsulta = new ConsultarConPaginacionHelper.ConfiguracionConsulta<ConsultarDocumentosFiltros>
        {
            Filtros = filtros,
            Pagina = pagina,
            TamanoPagina = tamanoPagina
        };

        var funcionesConsulta = ConsultarConPaginacionHelper.FuncionesConsultaFactory.Crear<Documento, DocumentoDto, ConsultarDocumentosFiltros>(
            consultarPaginado: (f, p, t, ct) => _repositorio.ConsultarAsync(f, p, t, ct),
            consultarTodos: (f, ct) => _repositorio.ConsultarTodosAsync(f, ct),
            mapearADto: MapearADto);

        var loggingContext = new ConsultarConPaginacionHelper.LoggingContext
        {
            Logger = _loggerEventGrid,
            NombreEntidad = "documentos"
        };

        return await ConsultarConPaginacionHelper.EjecutarConsultaAsync<Documento, DocumentoDto, ConsultarDocumentosFiltros>(
            configuracionConsulta: configuracionConsulta,
            funcionesConsulta: funcionesConsulta,
            loggingContext: loggingContext,
            cancellationToken: cancellationToken);
    }

    private static DocumentoDto MapearADto(Documento documento)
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
