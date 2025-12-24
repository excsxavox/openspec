using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para eliminar un catálogo maestro
/// </summary>
public interface IEliminarCatalogoMaestroCasoDeUso : ICasoDeUso<Guid, Resultado<bool>>
{
}

