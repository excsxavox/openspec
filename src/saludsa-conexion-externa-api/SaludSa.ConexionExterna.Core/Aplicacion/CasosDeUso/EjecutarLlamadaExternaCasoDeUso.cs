using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que ejecuta una llamada HTTP a un endpoint externo y devuelve la respuesta.
/// </summary>
public class EjecutarLlamadaExternaCasoDeUso : IEjecutarLlamadaExternaCasoDeUso
{
    private readonly IClienteHttpExterno _clienteHttpExterno;

    /// <summary>
    /// Inicializa el caso de uso con el cliente HTTP externo.
    /// </summary>
    /// <param name="clienteHttpExterno">Cliente para ejecutar llamadas HTTP.</param>
    public EjecutarLlamadaExternaCasoDeUso(IClienteHttpExterno clienteHttpExterno)
    {
        _clienteHttpExterno = clienteHttpExterno ?? throw new ArgumentNullException(nameof(clienteHttpExterno));
    }

    /// <summary>
    /// Ejecuta la llamada al endpoint externo y devuelve la respuesta sin modificar.
    /// </summary>
    public async Task<LlamadaExternaRespuesta> EjecutarAsync(
        LlamadaExternaRequest solicitud,
        CancellationToken cancellationToken = default)
    {
        return await _clienteHttpExterno.EjecutarAsync(solicitud, cancellationToken);
    }
}
