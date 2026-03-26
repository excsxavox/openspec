using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para eliminar (lógicamente) un catálogo
/// </summary>
public class EliminarCatalogoCasoDeUso : IEliminarCatalogoCasoDeUso
{
    private readonly ICatalogoRepositorio _repository;
    private readonly ILoggerPort _loggerEventGrid;

    public EliminarCatalogoCasoDeUso(
        ICatalogoRepositorio repository,
        ILoggerPort loggerEventGrid)
    {
        _repository = repository;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<Resultado<bool>> EjecutarAsync(Guid id, string usuarioAuditoria, CancellationToken cancellationToken = default)
    {
        try
        {
            var catalogo = await _repository.ObtenerPorIdAsync(id, cancellationToken);
            if (catalogo == null)
            {
                return Resultado<bool>.Fallo($"Catálogo con ID {id} no encontrado");
            }

            catalogo.Desactivar(usuarioAuditoria);
            await _repository.ActualizarAsync(catalogo, cancellationToken);

            return Resultado<bool>.Exito(true);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al eliminar catálogo",
                ex,
                new Dictionary<string, string>
                {
                    { "Id", id.ToString() }
                });
            return Resultado<bool>.Fallo($"Error al eliminar el catálogo: {ex.Message}");
        }
    }
}
