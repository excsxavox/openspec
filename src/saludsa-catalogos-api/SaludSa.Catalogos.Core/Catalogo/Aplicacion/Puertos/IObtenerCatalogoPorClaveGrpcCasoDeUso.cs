using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener catálogos por clave (gRPC)
/// </summary>
public interface IObtenerCatalogoPorClaveGrpcCasoDeUso : ICasoDeUso<ObtenerCatalogoPorClaveGrpcRequest, ObtenerCatalogoPorClaveGrpcResultado>
{
}

