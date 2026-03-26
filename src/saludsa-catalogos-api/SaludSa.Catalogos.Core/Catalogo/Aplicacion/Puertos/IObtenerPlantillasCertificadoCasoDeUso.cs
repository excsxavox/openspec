using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener plantillas de certificado desde Affinity
/// </summary>
public interface IObtenerPlantillasCertificadoCasoDeUso : ICasoDeUso<ObtenerPlantillasCertificadoRequest, ObtenerPlantillasCertificadoResultado>
{
}
