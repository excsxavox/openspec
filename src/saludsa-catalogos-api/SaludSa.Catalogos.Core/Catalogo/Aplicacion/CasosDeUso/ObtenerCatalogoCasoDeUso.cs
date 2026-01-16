using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un catálogo por ID
/// </summary>
public class ObtenerCatalogoCasoDeUso : IObtenerCatalogoCasoDeUso
{
    private readonly ICatalogoRepositorio _repository;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtenerCatalogoCasoDeUso(
        ICatalogoRepositorio repository,
        ILoggerPort loggerEventGrid)
    {
        _repository = repository;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<Resultado<CatalogoDto>> EjecutarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var catalogo = await _repository.ObtenerPorIdAsync(id, cancellationToken);

            if (catalogo == null)
                return Resultado<CatalogoDto>.Fallo($"Catalogo con ID {id} no encontrado");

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
            var idStr = id.ToString();
            _loggerEventGrid.Error("Error al obtener catalogo", ex, new Dictionary<string, string>
            {
                { "Id", idStr }
            });
            return Resultado<CatalogoDto>.Fallo($"Error al obtener el catalogo: {ex.Message}");
        }
    }
}
