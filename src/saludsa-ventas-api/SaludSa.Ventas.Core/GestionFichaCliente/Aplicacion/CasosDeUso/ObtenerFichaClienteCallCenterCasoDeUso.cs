using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene la ficha cliente call center por cédula: busca todos los intervinientes con esa cédula,
/// obtiene el IdAffinity de cada uno y ejecuta la cadena de manejadores una sola vez por IdAffinity distinto.
/// Si varios intervinientes comparten el mismo IdAffinity, solo se ejecuta una vez para ese IdAffinity.
/// </summary>
public class ObtenerFichaClienteCallCenterCasoDeUso : IObtenerFichaClienteCallCenterCasoDeUso
{
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IEnumerable<IFichaClienteCallCenterManejador> _manejadores;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    /// <param name="intervinienteRepositorio">Repositorio para buscar intervinientes por número de identificación.</param>
    /// <param name="clienteRepositorio">Repositorio para obtener el cliente (IdAffinity) por interviniente.</param>
    /// <param name="manejadores">Cadena de manejadores (orden: incidentes, cancelaciones, control-calidad, citas, servicio-cliente, welcome-campaign, complaint).</param>
    public ObtenerFichaClienteCallCenterCasoDeUso(
        IIntervinienteRepositorio intervinienteRepositorio,
        IClienteRepositorio clienteRepositorio,
        IEnumerable<IFichaClienteCallCenterManejador> manejadores)
    {
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _manejadores = manejadores ?? throw new ArgumentNullException(nameof(manejadores));
    }

    /// <inheritdoc />
    public async Task<FichaClienteCallCenterRespuestaPorCedula> EjecutarAsync(
        FichaClienteCallCenterRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var numeroIdentificacion = request.NumeroIdentificacion?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(numeroIdentificacion))
            {
                return new FichaClienteCallCenterRespuestaPorCedula(new List<FichaClienteCallCenterRespuesta>());
            }

            var intervinientes = await _intervinienteRepositorio.ConsultarTodosAsync(
                new ConsultarIntervinientesFiltros(NumeroIdentificacion: numeroIdentificacion),
                cancellationToken);

            var idsAffinityDistintos = new HashSet<int>();
            foreach (var interviniente in intervinientes)
            {
                var cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(interviniente.IdIntervinientes, cancellationToken);
                if (cliente?.IdAffinity != null)
                {
                    idsAffinityDistintos.Add(cliente.IdAffinity.Value);
                }
            }

            var resultados = new List<FichaClienteCallCenterRespuesta>();
            foreach (var idAffinityValor in idsAffinityDistintos)
            {
                var idAffinity = idAffinityValor.ToString();
                var items = new List<FichaClienteCallCenterItem>();

                foreach (var manejador in _manejadores)
                {
                    var item = await manejador.ObtenerItemAsync(idAffinity, cancellationToken);
                    items.Add(item);
                }

                resultados.Add(new FichaClienteCallCenterRespuesta(items, CodigoAffinity: idAffinity));
            }

            return new FichaClienteCallCenterRespuestaPorCedula(resultados);
        }
        catch (Exception ex)
        {
            throw new ErrorOperacionException("Error al obtener la ficha cliente call center por cédula", ex);
        }
    }
}
