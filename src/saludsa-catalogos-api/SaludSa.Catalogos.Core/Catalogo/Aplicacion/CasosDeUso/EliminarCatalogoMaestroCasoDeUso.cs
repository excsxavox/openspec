using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para eliminar (lógicamente) un catálogo maestro
/// </summary>
public class EliminarCatalogoMaestroCasoDeUso : IEliminarCatalogoMaestroCasoDeUso
{
    private readonly ICatalogoMaestroRepositorio _repository;
    private readonly ILogger<EliminarCatalogoMaestroCasoDeUso> _logger;

    public EliminarCatalogoMaestroCasoDeUso(
        ICatalogoMaestroRepositorio repository,
        ILogger<EliminarCatalogoMaestroCasoDeUso> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Resultado<bool>> EjecutarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Eliminando catálogo maestro con ID: {Id}", id);

            var eliminado = await _repository.EliminarAsync(id, cancellationToken);

            if (!eliminado)
            {
                _logger.LogWarning("Catálogo maestro con ID {Id} no encontrado", id);
                return Resultado<bool>.Fallo($"Catálogo maestro con ID {id} no encontrado");
            }

            _logger.LogInformation("Catálogo maestro eliminado exitosamente: {Id}", id);

            return Resultado<bool>.Exito(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar catálogo maestro con ID: {Id}", id);
            return Resultado<bool>.Fallo($"Error al eliminar el catálogo maestro: {ex.Message}");
        }
    }
}

