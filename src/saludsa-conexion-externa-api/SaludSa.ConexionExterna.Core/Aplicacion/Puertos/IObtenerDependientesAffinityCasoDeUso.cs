using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener dependientes desde Affinity API
/// </summary>
public interface IObtenerDependientesAffinityCasoDeUso : ICasoDeUso<string, List<DependienteAffinityDto>>
{
}
