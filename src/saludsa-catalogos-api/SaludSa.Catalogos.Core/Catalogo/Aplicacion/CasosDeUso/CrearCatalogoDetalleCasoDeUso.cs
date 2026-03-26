using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using Entidades = SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear un catálogo detalle
/// </summary>
public class CrearCatalogoDetalleCasoDeUso : ICrearCatalogoDetalleCasoDeUso
{
    private readonly ICatalogoDetalleRepositorio _detalleRepository;
    private readonly ICatalogoRepositorio _catalogoRepository;
    private readonly ILoggerPort _loggerEventGrid;

    public CrearCatalogoDetalleCasoDeUso(
        ICatalogoDetalleRepositorio detalleRepository,
        ICatalogoRepositorio catalogoRepository,
        ILoggerPort loggerEventGrid)
    {
        _detalleRepository = detalleRepository;
        _catalogoRepository = catalogoRepository;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<Resultado<CatalogoDetalleDto>> EjecutarAsync(
        CrearCatalogoDetalleDto dto, 
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validaciones
            if (string.IsNullOrWhiteSpace(dto.Codigo))
                return Resultado<CatalogoDetalleDto>.Fallo("El codigo del detalle es requerido");

            if (string.IsNullOrWhiteSpace(dto.Valor))
                return Resultado<CatalogoDetalleDto>.Fallo("El valor del detalle es requerido");

            // Verificar que el catalogo existe
            var catalogo = await _catalogoRepository.ObtenerPorIdAsync(dto.IdCatalogos, cancellationToken);
            if (catalogo == null)
                return Resultado<CatalogoDetalleDto>.Fallo($"El catalogo con ID {dto.IdCatalogos} no existe");

            // Crear entidad usando el constructor
            var detalle = new Entidades.CatalogoDetalle(
                new Entidades.CatalogoDetalle.DatosCatalogoDetalle(
                    dto.IdCatalogos,
                    dto.Codigo,
                    dto.Valor,
                    dto.Orden,
                    dto.IdCatalogoDetallePadre,
                    usuarioAuditoria));

            // Guardar
            detalle = await _detalleRepository.CrearAsync(detalle, cancellationToken);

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
                CodigoCatalogo = catalogo?.Codigo ?? string.Empty
            };

            return Resultado<CatalogoDetalleDto>.Exito(resultado);
        }
        catch (Exception ex)
        {
            var codigo = dto?.Codigo ?? string.Empty;
            _loggerEventGrid.Error("Error al crear catalogo detalle", ex, new Dictionary<string, string>
            {
                { "Codigo", codigo }
            });
            return Resultado<CatalogoDetalleDto>.Fallo($"Error al crear el catalogo detalle: {ex.Message}");
        }
    }
}
