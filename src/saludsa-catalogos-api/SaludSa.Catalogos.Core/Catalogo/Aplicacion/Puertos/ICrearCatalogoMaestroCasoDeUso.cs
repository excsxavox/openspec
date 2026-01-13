using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.DTOs;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para crear un catálogo maestro
/// </summary>
public interface ICrearCatalogoMaestroCasoDeUso : ICasoDeUso<CrearCatalogoMaestroDto, Resultado<CatalogoMaestroDto>>
{
}

