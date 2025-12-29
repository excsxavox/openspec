using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener productos
/// </summary>
public interface IObtenerProductosCasoDeUso : ICasoDeUso<ObtenerProductosRequest, ObtenerProductosResultado>
{
}

