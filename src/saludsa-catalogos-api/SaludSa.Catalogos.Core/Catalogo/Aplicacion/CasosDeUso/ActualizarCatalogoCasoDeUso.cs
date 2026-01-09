using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para actualizar un catálogo
/// </summary>
public class ActualizarCatalogoCasoDeUso : IActualizarCatalogoCasoDeUso
{
    private readonly ICatalogoRepositorio _repository;
    private readonly ILogger<ActualizarCatalogoCasoDeUso> _logger;

    public ActualizarCatalogoCasoDeUso(
        ICatalogoRepositorio repository,
        ILogger<ActualizarCatalogoCasoDeUso> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Resultado<CatalogoDto>> EjecutarAsync(
        ActualizarCatalogoDto dto, 
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Actualizando catálogo con ID: {Id}", dto.IdCatalogos);

            // Obtener catálogo existente
            var catalogo = await _repository.ObtenerPorIdAsync(dto.IdCatalogos, cancellationToken);

            if (catalogo == null)
            {
                _logger.LogWarning("Catálogo con ID {Id} no encontrado", dto.IdCatalogos);
                return Resultado<CatalogoDto>.Fallo($"Catálogo con ID {dto.IdCatalogos} no encontrado");
            }

            // Actualizar propiedades usando métodos de la entidad
            if (!string.IsNullOrWhiteSpace(dto.Valor))
            {
                catalogo.ActualizarValor(dto.Valor, usuarioAuditoria);
            }

            if (!string.IsNullOrWhiteSpace(dto.Codigo))
            {
                catalogo.ActualizarCodigo(dto.Codigo, usuarioAuditoria);
            }

            if (dto.Activo.HasValue)
            {
                if (dto.Activo.Value)
                {
                    catalogo.Reactivar(usuarioAuditoria);
                }
                else
                {
                    catalogo.Desactivar(usuarioAuditoria);
                }
            }

            // Guardar cambios
            catalogo = await _repository.ActualizarAsync(catalogo, cancellationToken);

            _logger.LogInformation("Catálogo actualizado exitosamente: {Id}", catalogo.IdCatalogos);

            var resultado = new CatalogoDto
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

            return Resultado<CatalogoDto>.Exito(resultado);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar catálogo con ID: {Id}", dto.IdCatalogos);
            return Resultado<CatalogoDto>.Fallo($"Error al actualizar el catálogo: {ex.Message}");
        }
    }
}
