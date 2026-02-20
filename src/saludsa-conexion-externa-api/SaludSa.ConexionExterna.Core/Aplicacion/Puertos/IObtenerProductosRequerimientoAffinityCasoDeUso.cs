using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener productos de requerimiento desde Affinity API
/// </summary>
public interface IObtenerProductosRequerimientoAffinityCasoDeUso 
    : ICasoDeUso<(string IdCompania, string Identificacion), List<ProductoRequerimientoAffinityDto>>
{
}
