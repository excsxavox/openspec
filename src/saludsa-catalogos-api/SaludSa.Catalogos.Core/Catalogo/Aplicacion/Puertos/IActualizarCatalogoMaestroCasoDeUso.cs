using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.DTOs;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para actualizar un catálogo maestro
/// </summary>
public interface IActualizarCatalogoMaestroCasoDeUso : ICasoDeUso<ActualizarCatalogoMaestroDto, Resultado<CatalogoMaestroDto>>
{
}

