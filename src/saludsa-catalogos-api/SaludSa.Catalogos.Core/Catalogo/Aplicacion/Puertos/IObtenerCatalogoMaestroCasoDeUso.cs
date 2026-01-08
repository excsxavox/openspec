using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener un catálogo maestro por ID
/// </summary>
public interface IObtenerCatalogoMaestroCasoDeUso : ICasoDeUso<Guid, Resultado<CatalogoMaestroDto>>
{
}

