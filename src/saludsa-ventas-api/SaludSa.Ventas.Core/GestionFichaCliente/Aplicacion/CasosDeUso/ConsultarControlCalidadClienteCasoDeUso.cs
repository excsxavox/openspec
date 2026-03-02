using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.GestionFichaCliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar los controles de calidad de un cliente
/// </summary>
public class ConsultarControlCalidadClienteCasoDeUso : IConsultarControlCalidadClienteCasoDeUso
{
    private readonly IControlCalidadClienteRepositorio _repositorio;

    /// <summary>
    /// Inicializa el caso de uso
    /// </summary>
    /// <param name="repositorio">Repositorio de controles de calidad</param>
    public ConsultarControlCalidadClienteCasoDeUso(IControlCalidadClienteRepositorio repositorio)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
    }

    /// <summary>
    /// Ejecuta la consulta de controles de calidad del cliente
    /// </summary>
    public async Task<ConsultarControlCalidadClienteResponse> EjecutarAsync(
        ConsultarControlCalidadClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var controles = await _repositorio.ConsultarPorIdClienteAsync(
                request.IdCliente,
                cancellationToken);

            return new ConsultarControlCalidadClienteResponse(controles);
        }
        catch (Exception ex)
        {
            throw new ErrorOperacionException("Error al consultar controles de calidad del cliente", ex);
        }
    }
}
