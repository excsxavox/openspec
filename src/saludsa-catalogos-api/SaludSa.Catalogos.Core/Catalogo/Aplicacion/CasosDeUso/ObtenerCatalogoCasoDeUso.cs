using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un catálogo por ID
/// </summary>
public class ObtenerCatalogoCasoDeUso : IObtenerCatalogoCasoDeUso
{
    private readonly ICatalogoRepositorio _repository;
    private readonly ILogger<ObtenerCatalogoCasoDeUso> _logger;

    public ObtenerCatalogoCasoDeUso(
        ICatalogoRepositorio repository,
        ILogger<ObtenerCatalogoCasoDeUso> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Resultado<CatalogoDto>> EjecutarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Obteniendo catálogo con ID: {Id}", id);

            var catalogo = await _repository.ObtenerPorIdAsync(id, cancellationToken);

            if (catalogo == null)
            {
                _logger.LogWarning("Catálogo con ID {Id} no encontrado", id);
                return Resultado<CatalogoDto>.Fallo($"Catálogo con ID {id} no encontrado");
            }

            var dto = new CatalogoDto
            {
                IdCatalogos = catalogo.IdCatalogos,
                IdCompania = catalogo.IdCompania,
                Codigo = catalogo.Codigo,
                Valor = catalogo.Valor,
                Activo = catalogo.Activo,
                FechaCreacion = catalogo.FechaCreacion,
                FechaModificacion = catalogo.FechaModificacion,
                FechaEliminacion = catalogo.FechaEliminacion,
                UsuarioCreacion = catalogo.UsuarioCreacion,
                UsuarioModificacion = catalogo.UsuarioModificacion,
                UsuarioEliminacion = catalogo.UsuarioEliminacion
            };

            return Resultado<CatalogoDto>.Exito(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener catálogo con ID: {Id}", id);
            return Resultado<CatalogoDto>.Fallo($"Error al obtener el catálogo: {ex.Message}");
        }
    }
}
