using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.GestionFichaCliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar las cancelaciones de contrato de un cliente
/// </summary>
public class ConsultarCancelacionesClienteCasoDeUso : IConsultarCancelacionesClienteCasoDeUso
{
    private readonly ICancelacionesClienteRepositorio _repositorio;

    /// <summary>
    /// Inicializa el caso de uso
    /// </summary>
    /// <param name="repositorio">Repositorio de cancelaciones</param>
    public ConsultarCancelacionesClienteCasoDeUso(ICancelacionesClienteRepositorio repositorio)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
    }

    /// <summary>
    /// Ejecuta la consulta de cancelaciones del cliente
    /// </summary>
    public async Task<ConsultarCancelacionesClienteResponse> EjecutarAsync(
        ConsultarCancelacionesClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var cancelaciones = await _repositorio.ConsultarPorIdClienteAsync(
                request.IdCliente,
                cancellationToken);

            return new ConsultarCancelacionesClienteResponse(cancelaciones);
        }
        catch (Exception ex)
        {
            throw new ErrorOperacionException("Error al consultar cancelaciones del cliente", ex);
        }
    }
}
