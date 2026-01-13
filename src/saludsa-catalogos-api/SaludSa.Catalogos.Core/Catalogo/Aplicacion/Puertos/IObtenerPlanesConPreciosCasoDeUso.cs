using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener planes con precios organizados jerárquicamente
/// </summary>
public interface IObtenerPlanesConPreciosCasoDeUso : ICasoDeUso<ObtenerPlanesConPreciosRequest, ObtenerPlanesConPreciosResultado>
{
}
