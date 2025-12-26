using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener planes
/// </summary>
public interface IObtenerPlanesCasoDeUso : ICasoDeUso<ObtenerPlanesRequest, ObtenerPlanesResultado>
{
}

