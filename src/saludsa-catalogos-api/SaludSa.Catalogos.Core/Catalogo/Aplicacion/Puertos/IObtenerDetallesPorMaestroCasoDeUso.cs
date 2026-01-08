using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener detalles activos de un catálogo maestro
/// </summary>
public interface IObtenerDetallesPorMaestroCasoDeUso : ICasoDeUso<Guid, Resultado<List<CatalogoDetalleDto>>>
{
}

