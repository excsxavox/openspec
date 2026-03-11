using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un detalle de catálogo por IdCatalogoDetalles.
/// </summary>
public class ObtenerCatalogoDetallePorIdCasoDeUso : IObtenerCatalogoDetallePorIdCasoDeUso
{
    private readonly ICatalogoDetalleRepositorio _detalleRepository;

    public ObtenerCatalogoDetallePorIdCasoDeUso(ICatalogoDetalleRepositorio detalleRepository)
    {
        _detalleRepository = detalleRepository ?? throw new ArgumentNullException(nameof(detalleRepository));
    }

    /// <inheritdoc />
    public async Task<Resultado<CatalogoDetalleDto?>> EjecutarAsync(Guid idCatalogoDetalles, CancellationToken cancellationToken = default)
    {
        var detalle = await _detalleRepository.ObtenerPorIdAsync(idCatalogoDetalles, cancellationToken);
        if (detalle == null)
        {
            return Resultado<CatalogoDetalleDto?>.Exito(null);
        }

        var dto = new CatalogoDetalleDto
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
            CodigoCatalogo = detalle.Catalogo?.Codigo,
            CodigoAffinity = detalle.CodigoAffinity,
            JsonAffinity = detalle.JsonAffinity
        };
        return Resultado<CatalogoDetalleDto?>.Exito(dto);
    }
}
