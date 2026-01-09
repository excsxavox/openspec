using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener detalles por padre (jerarquía)
/// </summary>
public interface IObtenerDetallesPorNivelCasoDeUso
{
    Task<Resultado<List<CatalogoDetalleDto>>> EjecutarAsync(Guid idCatalogos, Guid? idCatalogoDetallePadre, CancellationToken cancellationToken = default);
}

