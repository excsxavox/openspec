using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener un catálogo por ID
/// </summary>
public interface IObtenerCatalogoCasoDeUso : ICasoDeUso<Guid, Resultado<CatalogoDto>>
{
}

