using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para actualizar un catálogo maestro
/// </summary>
public interface IActualizarCatalogoMaestroCasoDeUso : ICasoDeUso<ActualizarCatalogoMaestroDto, Resultado<CatalogoMaestroDto>>
{
}

