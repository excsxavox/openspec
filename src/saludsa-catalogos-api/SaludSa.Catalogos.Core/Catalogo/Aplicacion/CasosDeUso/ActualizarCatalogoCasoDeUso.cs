using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para actualizar un catálogo
/// </summary>
public class ActualizarCatalogoCasoDeUso : IActualizarCatalogoCasoDeUso
{
    private readonly ICatalogoRepositorio _repository;
    private readonly ILoggerPort _loggerEventGrid;

    public ActualizarCatalogoCasoDeUso(
        ICatalogoRepositorio repository,
        ILoggerPort loggerEventGrid)
    {
        _repository = repository;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<Resultado<CatalogoDto>> EjecutarAsync(
        ActualizarCatalogoDto dto, 
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener catálogo existente
            var catalogo = await _repository.ObtenerPorIdAsync(dto.IdCatalogos, cancellationToken);

            if (catalogo == null)
            {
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
            _loggerEventGrid.Error(
                "Error al actualizar catálogo",
                ex,
                new Dictionary<string, string>
                {
                    { "Id", dto.IdCatalogos.ToString() }
                });
            return Resultado<CatalogoDto>.Fallo($"Error al actualizar el catálogo: {ex.Message}");
        }
    }
}
