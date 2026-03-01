using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene la ficha cliente call center: resuelve IdAffinity desde idCliente y ejecuta la cadena de manejadores (cada uno llama a una API externa con client_id = IdAffinity).
/// </summary>
public class ObtenerFichaClienteCallCenterCasoDeUso : IObtenerFichaClienteCallCenterCasoDeUso
{
    private const string ClaveLogIdCliente = "IdCliente";

    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IEnumerable<IFichaClienteCallCenterManejador> _manejadores;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso
    /// </summary>
    /// <param name="clienteRepositorio">Repositorio para obtener IdAffinity del cliente</param>
    /// <param name="manejadores">Cadena de manejadores (orden: incidentes, cancelaciones, control-calidad, citas, servicio-cliente, welcome-campaign, complaint)</param>
    /// <param name="loggerEventGrid">Logger</param>
    public ObtenerFichaClienteCallCenterCasoDeUso(
        IClienteRepositorio clienteRepositorio,
        IEnumerable<IFichaClienteCallCenterManejador> manejadores,
        ILoggerPort loggerEventGrid)
    {
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _manejadores = manejadores ?? throw new ArgumentNullException(nameof(manejadores));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<FichaClienteCallCenterRespuesta> EjecutarAsync(
        FichaClienteCallCenterRequest request,
        CancellationToken cancellationToken = default)
    {
        var cliente = await _clienteRepositorio.ObtenerPorIdAsync(request.IdCliente, cancellationToken);
        if (cliente == null || !cliente.IdAffinity.HasValue)
        {
            _loggerEventGrid.Warning(
                "Cliente no encontrado o sin IdAffinity para ficha call center",
                new Dictionary<string, string>
                {
                    { ClaveLogIdCliente, request.IdCliente.ToString() }
                });
            return new FichaClienteCallCenterRespuesta(new List<FichaClienteCallCenterItem>(), CodigoAffinity: null);
        }

        var idAffinity = cliente.IdAffinity.Value.ToString();
        var items = new List<FichaClienteCallCenterItem>();

        foreach (var manejador in _manejadores)
        {
            var item = await manejador.ObtenerItemAsync(idAffinity, cancellationToken);
            items.Add(item);
        }

        return new FichaClienteCallCenterRespuesta(items, CodigoAffinity: idAffinity);
    }
}
