using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener los detalles activos de un catálogo maestro por su código.
/// </summary>
public interface IObtenerDetallesPorCodigoMaestroCasoDeUso
{
    /// <summary>
    /// Ejecuta la consulta de detalles del catálogo maestro identificado por código.
    /// </summary>
    /// <param name="request">Código del catálogo y opcionalmente id de compañía.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista de detalles activos o fallo si el catálogo no existe.</returns>
    Task<Resultado<List<CatalogoDetalleDto>>> EjecutarAsync(
        ObtenerDetallesPorCodigoMaestroRequest request,
        CancellationToken cancellationToken = default);
}
