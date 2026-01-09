using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para eliminar (lógicamente) un catálogo
/// </summary>
public class EliminarCatalogoCasoDeUso : IEliminarCatalogoCasoDeUso
{
    private readonly ICatalogoRepositorio _repository;
    private readonly ILogger<EliminarCatalogoCasoDeUso> _logger;

    public EliminarCatalogoCasoDeUso(
        ICatalogoRepositorio repository,
        ILogger<EliminarCatalogoCasoDeUso> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Resultado<bool>> EjecutarAsync(Guid id, string usuarioAuditoria, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Eliminando catálogo con ID: {Id}", id);

            var catalogo = await _repository.ObtenerPorIdAsync(id, cancellationToken);
            if (catalogo == null)
            {
                _logger.LogWarning("Catálogo con ID {Id} no encontrado", id);
                return Resultado<bool>.Fallo($"Catálogo con ID {id} no encontrado");
            }

            catalogo.Desactivar(usuarioAuditoria);
            await _repository.ActualizarAsync(catalogo, cancellationToken);

            _logger.LogInformation("Catálogo eliminado exitosamente: {Id}", id);

            return Resultado<bool>.Exito(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar catálogo con ID: {Id}", id);
            return Resultado<bool>.Fallo($"Error al eliminar el catálogo: {ex.Message}");
        }
    }
}
