using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para generar un requerimiento en Affinity API
/// </summary>
public interface IGenerarRequerimientoAffinityCasoDeUso 
    : ICasoDeUso<GenerarRequerimientoAffinityRequest, GenerarRequerimientoAffinityDto?>
{
}
