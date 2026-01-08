using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener detalles por nivel de un catálogo maestro
/// </summary>
public interface IObtenerDetallesPorNivelCasoDeUso
{
    Task<Resultado<List<CatalogoDetalleDto>>> EjecutarAsync(Guid idCatalogoMaestro, int nivel, CancellationToken cancellationToken = default);
}

