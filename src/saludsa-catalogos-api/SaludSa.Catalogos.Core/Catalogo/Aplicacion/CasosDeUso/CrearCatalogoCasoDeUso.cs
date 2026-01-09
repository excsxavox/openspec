using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using Entidades = SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear un catálogo
/// </summary>
public class CrearCatalogoCasoDeUso : ICrearCatalogoCasoDeUso
{
    private readonly ICatalogoRepositorio _repository;
    private readonly ILogger<CrearCatalogoCasoDeUso> _logger;

    public CrearCatalogoCasoDeUso(
        ICatalogoRepositorio repository,
        ILogger<CrearCatalogoCasoDeUso> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Resultado<CatalogoDto>> EjecutarAsync(
        CrearCatalogoDto dto, 
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Creando catálogo con código: {Codigo}", dto.Codigo);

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

            _logger.LogInformation("Catálogo creado exitosamente: {Id} - {Codigo}", catalogo.IdCatalogos, catalogo.Codigo);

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
            _logger.LogError(ex, "Error al crear catálogo: {Codigo}", dto.Codigo);
            return Resultado<CatalogoDto>.Fallo($"Error al crear el catálogo: {ex.Message}");
        }
    }
}
