using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para actualizar un catálogo maestro
/// </summary>
public class ActualizarCatalogoMaestroCasoDeUso : IActualizarCatalogoMaestroCasoDeUso
{
    private readonly ICatalogoMaestroRepositorio _repository;
    private readonly ILogger<ActualizarCatalogoMaestroCasoDeUso> _logger;

    public ActualizarCatalogoMaestroCasoDeUso(
        ICatalogoMaestroRepositorio repository,
        ILogger<ActualizarCatalogoMaestroCasoDeUso> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Resultado<CatalogoMaestroDto>> EjecutarAsync(
        ActualizarCatalogoMaestroDto dto, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Actualizando catálogo maestro con ID: {Id}", dto.IdCatalogoMaestro);

            // Obtener catálogo existente
            var catalogo = await _repository.ObtenerPorIdAsync(dto.IdCatalogoMaestro, cancellationToken);

            if (catalogo == null)
            {
                _logger.LogWarning("Catálogo maestro con ID {Id} no encontrado", dto.IdCatalogoMaestro);
                return Resultado<CatalogoMaestroDto>.Fallo($"Catálogo maestro con ID {dto.IdCatalogoMaestro} no encontrado");
            }

            // Actualizar propiedades
            catalogo.Valor = dto.Valor;
            catalogo.OrdenNivel = dto.OrdenNivel;
            catalogo.EstaActivo = dto.EstaActivo;

            // Guardar cambios
            catalogo = await _repository.ActualizarAsync(catalogo, cancellationToken);

            _logger.LogInformation("Catálogo maestro actualizado exitosamente: {Id}", catalogo.IdCatalogoMaestro);

            var resultado = new CatalogoMaestroDto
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

            return Resultado<CatalogoMaestroDto>.Exito(resultado);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar catálogo maestro con ID: {Id}", dto.IdCatalogoMaestro);
            return Resultado<CatalogoMaestroDto>.Fallo($"Error al actualizar el catálogo maestro: {ex.Message}");
        }
    }
}
