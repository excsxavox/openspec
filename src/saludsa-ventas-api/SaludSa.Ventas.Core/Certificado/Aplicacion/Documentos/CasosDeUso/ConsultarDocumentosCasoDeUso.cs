using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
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
        try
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

            RespuestaConsultaRepositorio<DocumentoDto> respuestaRepositorio;

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                // Consulta paginada
                var (documentos, totalRegistros) = await _repositorio.ConsultarAsync(
                    filtros,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                var documentosDto = documentos.Select(d => MapearADto(d)).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<DocumentoDto>.ConPaginacion(
                    datos: documentosDto,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value);
            }
            else
            {
                // Consulta sin paginación (todos los registros)
                var documentos = await _repositorio.ConsultarTodosAsync(
                    filtros,
                    cancellationToken);

                var documentosDto = documentos.Select(d => MapearADto(d)).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<DocumentoDto>.SinPaginacion(documentosDto);
            }

            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar documentos",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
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
            Activo: documento.Activo,
            FechaCreacion: documento.FechaCreacion,
            FechaModificacion: documento.FechaModificacion,
            FechaEliminacion: documento.FechaEliminacion,
            UsuarioCreacion: documento.UsuarioCreacion,
            UsuarioModificacion: documento.UsuarioModificacion,
            UsuarioEliminacion: documento.UsuarioEliminacion);
    }
}
