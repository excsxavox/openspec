using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para precargar catálogos
/// </summary>
public interface IPrecargarCatalogosCasoDeUso : ICasoDeUso<object, PrecargarCatalogosDto>
{
}

