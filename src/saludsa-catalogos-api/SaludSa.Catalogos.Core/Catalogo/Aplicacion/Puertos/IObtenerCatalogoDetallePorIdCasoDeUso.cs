using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener un detalle de catálogo por su IdCatalogoDetalles.
/// </summary>
public interface IObtenerCatalogoDetallePorIdCasoDeUso
{
    /// <summary>
    /// Obtiene el detalle por id. Devuelve null si no existe.
    /// </summary>
    Task<Resultado<CatalogoDetalleDto?>> EjecutarAsync(Guid idCatalogoDetalles, CancellationToken cancellationToken = default);
}
