using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener detalles por nivel de un catálogo maestro
/// </summary>
public interface IObtenerDetallesPorNivelCasoDeUso
{
    Task<Resultado<List<CatalogoDetalleDto>>> EjecutarAsync(Guid idCatalogoMaestro, int nivel, CancellationToken cancellationToken = default);
}

