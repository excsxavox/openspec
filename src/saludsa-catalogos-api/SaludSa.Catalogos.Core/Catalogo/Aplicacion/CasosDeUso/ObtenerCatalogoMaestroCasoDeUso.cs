using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un catálogo maestro por ID
/// </summary>
public class ObtenerCatalogoMaestroCasoDeUso : IObtenerCatalogoMaestroCasoDeUso
{
    private readonly ICatalogoMaestroRepositorio _repository;
    private readonly ILogger<ObtenerCatalogoMaestroCasoDeUso> _logger;

    public ObtenerCatalogoMaestroCasoDeUso(
        ICatalogoMaestroRepositorio repository,
        ILogger<ObtenerCatalogoMaestroCasoDeUso> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Resultado<CatalogoMaestroDto>> EjecutarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Obteniendo catálogo maestro con ID: {Id}", id);

            var catalogo = await _repository.ObtenerPorIdAsync(id, cancellationToken);

            if (catalogo == null)
            {
                _logger.LogWarning("Catálogo maestro con ID {Id} no encontrado", id);
                return Resultado<CatalogoMaestroDto>.Fallo($"Catálogo maestro con ID {id} no encontrado");
            }

            var dto = new CatalogoMaestroDto
            {
                IdCatalogoMaestro = catalogo.IdCatalogoMaestro,
                IdEmpresa = catalogo.IdEmpresa,
                Codigo = catalogo.Codigo,
                Valor = catalogo.Valor,
                OrdenNivel = catalogo.OrdenNivel,
                EstaActivo = catalogo.EstaActivo,
                FechaCreacion = catalogo.FechaCreacion,
                FechaActualizacion = catalogo.FechaActualizacion
            };

            return Resultado<CatalogoMaestroDto>.Exito(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener catálogo maestro con ID: {Id}", id);
            return Resultado<CatalogoMaestroDto>.Fallo($"Error al obtener el catálogo maestro: {ex.Message}");
        }
    }
}

