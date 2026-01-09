using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener un catálogo con todos sus detalles
/// </summary>
public interface IObtenerCatalogoDetallesCasoDeUso
{
    Task<Resultado<CatalogoCompletoDto>> EjecutarAsync(string codigo, Guid? idCompania, CancellationToken cancellationToken = default);
}

