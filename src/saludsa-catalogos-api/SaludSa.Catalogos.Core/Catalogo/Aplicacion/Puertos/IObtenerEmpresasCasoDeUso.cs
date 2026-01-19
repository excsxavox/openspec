using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener empresas con filtro opcional por classification_id
/// </summary>
public interface IObtenerEmpresasCasoDeUso : ICasoDeUso<ObtenerEmpresasRequest, ObtenerCatalogoDinamicoResultado>
{
}

