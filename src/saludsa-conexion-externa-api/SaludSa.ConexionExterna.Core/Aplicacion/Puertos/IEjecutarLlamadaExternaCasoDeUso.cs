using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para ejecutar llamadas a endpoints externos a través del proxy.
/// </summary>
public interface IEjecutarLlamadaExternaCasoDeUso : ICasoDeUso<LlamadaExternaRequest, LlamadaExternaRespuesta>
{
}
