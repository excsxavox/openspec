using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using Entidades = SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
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
    private readonly ICatalogoRepositorio _catalogoRepository;
    private readonly ILogger<CrearCatalogoDetalleCasoDeUso> _logger;

    public CrearCatalogoDetalleCasoDeUso(
        ICatalogoDetalleRepositorio detalleRepository,
        ICatalogoRepositorio catalogoRepository,
        ILogger<CrearCatalogoDetalleCasoDeUso> logger)
    {
        _detalleRepository = detalleRepository;
        _catalogoRepository = catalogoRepository;
        _logger = logger;
    }

    public async Task<Resultado<CatalogoDetalleDto>> EjecutarAsync(
        CrearCatalogoDetalleDto dto, 
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Creando catálogo detalle con código: {Codigo} para catálogo: {IdCatalogos}", 
                dto.Codigo, dto.IdCatalogos);

            // Validaciones
            if (string.IsNullOrWhiteSpace(dto.Codigo))
            {
                return Resultado<CatalogoDetalleDto>.Fallo("El código del detalle es requerido");
            }

            if (string.IsNullOrWhiteSpace(dto.Valor))
            {
                return Resultado<CatalogoDetalleDto>.Fallo("El valor del detalle es requerido");
            }

            // Verificar que el catálogo existe
            var catalogo = await _catalogoRepository.ObtenerPorIdAsync(dto.IdCatalogos, cancellationToken);
            if (catalogo == null)
            {
                return Resultado<CatalogoDetalleDto>.Fallo($"El catálogo con ID {dto.IdCatalogos} no existe");
            }

            // Crear entidad usando el constructor
            var detalle = new Entidades.CatalogoDetalle(
                dto.IdCatalogos,
                dto.Codigo,
                dto.Valor,
                dto.Orden,
                dto.IdCatalogoDetallePadre,
                usuarioAuditoria);

            // Guardar
            detalle = await _detalleRepository.CrearAsync(detalle, cancellationToken);

            _logger.LogInformation("Catálogo detalle creado exitosamente: {Id} - {Codigo}", 
                detalle.IdCatalogoDetalles, detalle.Codigo);

            var resultado = new CatalogoDetalleDto
            {
                IdCatalogoDetalles = detalle.IdCatalogoDetalles,
                IdCatalogos = detalle.IdCatalogos,
                IdCatalogoDetallePadre = detalle.IdCatalogoDetallePadre,
                Codigo = detalle.Codigo,
                Valor = detalle.Valor,
                Orden = detalle.Orden,
                Activo = detalle.Activo,
                FechaCreacion = detalle.FechaCreacion,
                FechaModificacion = detalle.FechaModificacion,
                FechaEliminacion = detalle.FechaEliminacion,
                UsuarioCreacion = detalle.UsuarioCreacion,
                UsuarioModificacion = detalle.UsuarioModificacion,
                UsuarioEliminacion = detalle.UsuarioEliminacion,
                CodigoCatalogo = catalogo.Codigo
            };

            return Resultado<CatalogoDetalleDto>.Exito(resultado);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear catálogo detalle: {Codigo}", dto.Codigo);
            return Resultado<CatalogoDetalleDto>.Fallo($"Error al crear el catálogo detalle: {ex.Message}");
        }
    }
}
