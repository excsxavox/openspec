using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener todos los catálogos maestros activos
/// </summary>
public interface IObtenerTodosCatalogosMaestrosCasoDeUso : ICasoDeUso<Guid, ObtenerTodosCatalogosMaestrosResultado>
{
}

