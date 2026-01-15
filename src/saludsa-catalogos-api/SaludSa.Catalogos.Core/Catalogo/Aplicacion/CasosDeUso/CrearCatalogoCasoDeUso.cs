using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using Entidades = SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear un catálogo
/// </summary>
public class CrearCatalogoCasoDeUso : ICrearCatalogoCasoDeUso
{
    private readonly ICatalogoRepositorio _repository;
    private readonly ILoggerPort _loggerEventGrid;

    public CrearCatalogoCasoDeUso(
        ICatalogoRepositorio repository,
        ILoggerPort loggerEventGrid)
    {
        _repository = repository;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<Resultado<CatalogoDto>> EjecutarAsync(
        CrearCatalogoDto dto, 
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validaciones
            if (string.IsNullOrWhiteSpace(dto.Codigo))
            {
                return Resultado<CatalogoDto>.Fallo("El código del catálogo es requerido");
            }

            if (string.IsNullOrWhiteSpace(dto.Valor))
            {
                return Resultado<CatalogoDto>.Fallo("El valor del catálogo es requerido");
            }

            // Verificar si ya existe
            var existente = await _repository.ObtenerPorCodigoAsync(dto.Codigo, dto.IdCompania, cancellationToken);
            if (existente != null)
            {
                var mensaje = dto.IdCompania.HasValue 
                    ? $"Ya existe un catálogo con el código '{dto.Codigo}' para esta compañía"
                    : $"Ya existe un catálogo con el código '{dto.Codigo}' sin compañía";
                return Resultado<CatalogoDto>.Fallo(mensaje);
            }

            // Crear entidad usando el constructor
            var catalogo = new Entidades.Catalogo(
                dto.IdCompania,
                dto.Codigo,
                dto.Valor,
                usuarioAuditoria);

            // Guardar
            catalogo = await _repository.CrearAsync(catalogo, cancellationToken);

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
                "Error al crear catálogo",
                ex,
                new Dictionary<string, string>
                {
                    { "Codigo", dto.Codigo ?? string.Empty }
                });
            return Resultado<CatalogoDto>.Fallo($"Error al crear el catálogo: {ex.Message}");
        }
    }
}
