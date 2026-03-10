using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener la ficha cliente call center.
/// Recibe la cédula del interviniente; busca todos los intervinientes con esa cédula y por cada uno (y su IdAffinity) ejecuta la cadena de manejadores (llamadas a APIs externas).
/// </summary>
public interface IObtenerFichaClienteCallCenterCasoDeUso
{
    /// <summary>
    /// Busca todos los intervinientes con la cédula indicada; por cada cliente asociado con IdAffinity llama a cada API externa (incidentes, cancelaciones, etc.) y devuelve una ficha por cliente.
    /// </summary>
    /// <param name="request">Request con número de identificación (cédula) del interviniente.</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de fichas, una por cada cliente (IdAffinity) encontrado con esa cédula.</returns>
    Task<FichaClienteCallCenterRespuestaPorCedula> EjecutarAsync(
        FichaClienteCallCenterRequest request,
        CancellationToken cancellationToken = default);
}
