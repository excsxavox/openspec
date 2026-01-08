using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear un catálogo maestro
/// </summary>
public class CrearCatalogoMaestroCasoDeUso : ICrearCatalogoMaestroCasoDeUso
{
    private readonly ICatalogoMaestroRepositorio _repository;
    private readonly ILogger<CrearCatalogoMaestroCasoDeUso> _logger;

    public CrearCatalogoMaestroCasoDeUso(
        ICatalogoMaestroRepositorio repository,
        ILogger<CrearCatalogoMaestroCasoDeUso> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Resultado<CatalogoMaestroDto>> EjecutarAsync(
        CrearCatalogoMaestroDto dto, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Creando catálogo maestro con código: {Codigo}", dto.Codigo);

            // Validaciones
            if (string.IsNullOrWhiteSpace(dto.Codigo))
            {
                return Resultado<CatalogoMaestroDto>.Fallo("El código del catálogo es requerido");
            }

            if (string.IsNullOrWhiteSpace(dto.Valor))
            {
                return Resultado<CatalogoMaestroDto>.Fallo("El valor del catálogo es requerido");
            }

            // Verificar si ya existe
            var existente = await _repository.ObtenerPorCodigoAsync(dto.Codigo, dto.IdEmpresa, cancellationToken);
            if (existente != null)
            {
                return Resultado<CatalogoMaestroDto>.Fallo($"Ya existe un catálogo maestro con el código '{dto.Codigo}' para esta empresa");
            }

            // Crear entidad
            var catalogo = new CatalogoMaestro
            {
                IdEmpresa = dto.IdEmpresa,
                Codigo = dto.Codigo,
                Valor = dto.Valor,
                OrdenNivel = dto.OrdenNivel,
                EstaActivo = true
            };

            // Guardar
            catalogo = await _repository.CrearAsync(catalogo, cancellationToken);

            _logger.LogInformation("Catálogo maestro creado exitosamente: {Id} - {Codigo}", catalogo.IdCatalogoMaestro, catalogo.Codigo);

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
            _logger.LogError(ex, "Error al crear catálogo maestro: {Codigo}", dto.Codigo);
            return Resultado<CatalogoMaestroDto>.Fallo($"Error al crear el catálogo maestro: {ex.Message}");
        }
    }
}
