using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de salida para ejecutar llamadas HTTP a endpoints externos.
/// </summary>
public interface IClienteHttpExterno
{
    /// <summary>
    /// Ejecuta una llamada HTTP al endpoint especificado y devuelve la respuesta.
    /// </summary>
    /// <param name="request">Solicitud con URL, método, encabezados y cuerpo.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta del endpoint externo (código, encabezados, contenido).</returns>
    Task<LlamadaExternaRespuesta> EjecutarAsync(
        LlamadaExternaRequest request,
        CancellationToken cancellationToken = default);
}
