using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear un catálogo detalle
/// </summary>
public class CrearCatalogoDetalleCasoDeUso : ICrearCatalogoDetalleCasoDeUso
{
    private readonly ICatalogoDetalleRepositorio _detalleRepository;
    private readonly ICatalogoMaestroRepositorio _maestroRepository;
    private readonly ILogger<CrearCatalogoDetalleCasoDeUso> _logger;

    public CrearCatalogoDetalleCasoDeUso(
        ICatalogoDetalleRepositorio detalleRepository,
        ICatalogoMaestroRepositorio maestroRepository,
        ILogger<CrearCatalogoDetalleCasoDeUso> logger)
    {
        _detalleRepository = detalleRepository;
        _maestroRepository = maestroRepository;
        _logger = logger;
    }

    public async Task<Resultado<CatalogoDetalleDto>> EjecutarAsync(
        CrearCatalogoDetalleDto dto, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Creando catálogo detalle con código: {Codigo} para maestro: {IdMaestro}", 
                dto.CodigoDetalle, dto.IdCatalogoMaestro);

            // Validaciones
            if (string.IsNullOrWhiteSpace(dto.CodigoDetalle))
            {
                return Resultado<CatalogoDetalleDto>.Fallo("El código del detalle es requerido");
            }

            if (string.IsNullOrWhiteSpace(dto.Valor))
            {
                return Resultado<CatalogoDetalleDto>.Fallo("El valor del detalle es requerido");
            }

            // Verificar que el maestro existe
            var maestro = await _maestroRepository.ObtenerPorIdAsync(dto.IdCatalogoMaestro, cancellationToken);
            if (maestro == null)
            {
                return Resultado<CatalogoDetalleDto>.Fallo($"El catálogo maestro con ID {dto.IdCatalogoMaestro} no existe");
            }

            // Crear entidad
            var detalle = new CatalogoDetalle
            {
                IdCatalogoMaestro = dto.IdCatalogoMaestro,
                IdEmpresa = dto.IdEmpresa,
                Nivel = dto.Nivel,
                CodigoDetalle = dto.CodigoDetalle,
                Valor = dto.Valor,
                OrdenNivel = dto.OrdenNivel,
                OrdenRelacion = dto.OrdenRelacion,
                EstaActivo = true
            };

            // Guardar
            detalle = await _detalleRepository.CrearAsync(detalle, cancellationToken);

            _logger.LogInformation("Catálogo detalle creado exitosamente: {Id} - {Codigo}", 
                detalle.IdCatalogoDetalle, detalle.CodigoDetalle);

            var resultado = new CatalogoDetalleDto
            {
                IdCatalogoDetalle = detalle.IdCatalogoDetalle,
                IdCatalogoMaestro = detalle.IdCatalogoMaestro,
                IdEmpresa = detalle.IdEmpresa,
                Nivel = detalle.Nivel,
                CodigoDetalle = detalle.CodigoDetalle,
                Valor = detalle.Valor,
                OrdenNivel = detalle.OrdenNivel,
                OrdenRelacion = detalle.OrdenRelacion,
                EstaActivo = detalle.EstaActivo,
                FechaCreacion = detalle.FechaCreacion,
                FechaActualizacion = detalle.FechaActualizacion,
                CodigoMaestro = maestro.Codigo
            };

            return Resultado<CatalogoDetalleDto>.Exito(resultado);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear catálogo detalle: {Codigo}", dto.CodigoDetalle);
            return Resultado<CatalogoDetalleDto>.Fallo($"Error al crear el catálogo detalle: {ex.Message}");
        }
    }
}
