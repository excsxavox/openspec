using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener grupos de productos
/// </summary>
public interface IObtenerGruposProductoCasoDeUso : ICasoDeUso<ObtenerGruposProductoRequest, ObtenerGruposProductoResultado>
{
}

