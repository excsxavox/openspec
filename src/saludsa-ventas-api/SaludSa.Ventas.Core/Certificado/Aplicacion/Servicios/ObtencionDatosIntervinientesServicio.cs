using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio que obtiene datos de intervinientes (dirección, email, contacto) a partir de un cliente
/// </summary>
public class ObtencionDatosIntervinientesServicio : IObtencionDatosIntervinientesServicio
{
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia del servicio de obtención de datos de intervinientes
    /// </summary>
    /// <param name="clienteRepositorio">Repositorio para obtener datos del cliente</param>
    /// <param name="intervinienteRepositorio">Repositorio para obtener datos del interviniente</param>
    /// <param name="loggerEventGrid">Logger para registrar errores</param>
    public ObtencionDatosIntervinientesServicio(
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<(string? Direccion, string? Email)> ObtenerDatosIntervinientePorClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken)
    {
        try
        {
            var idInterviniente = await ObtenerIdIntervinienteDeClienteAsync(idCliente, cancellationToken);
            if (!idInterviniente.HasValue)
            {
                return (null, null);
            }

            var interviniente = await _intervinienteRepositorio.ObtenerPorIdAsync(
                idInterviniente.Value,
                cancellationToken);

            if (interviniente == null)
            {
                return (null, null);
            }

            return (interviniente.Direccion, interviniente.CorreoElectronico);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener datos de interviniente por cliente",
                ex);
            return (null, null);
        }
    }

    /// <inheritdoc />
    public async Task<(string? Email, string? Telefono, string? Ciudad)> ObtenerDatosContactoIntervinientePorClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken)
    {
        try
        {
            var cliente = await _clienteRepositorio.ObtenerPorIdAsync(idCliente, cancellationToken);
            if (cliente == null || cliente.IdIntervinientes == Guid.Empty)
            {
                return (null, null, null);
            }

            var interviniente = await _intervinienteRepositorio.ObtenerPorIdAsync(
                cliente.IdIntervinientes,
                cancellationToken);

            if (interviniente == null)
            {
                return (null, null, null);
            }

            // Celular → casa → oficina (TelefonoTrabajo) para certificado/Affinity
            string? telefonoRaw;
            if (!string.IsNullOrWhiteSpace(interviniente.Celular))
            {
                telefonoRaw = interviniente.Celular;
            }
            else if (!string.IsNullOrWhiteSpace(interviniente.Telefono))
            {
                telefonoRaw = interviniente.Telefono;
            }
            else
            {
                telefonoRaw = cliente.TelefonoTrabajo;
            }
            string? telefono = TelefonosJsonHelper.ObtenerPrimerTelefono(telefonoRaw)
                ?? (string.IsNullOrWhiteSpace(telefonoRaw) ? null : telefonoRaw.Trim());

            return (interviniente.CorreoElectronico, telefono, null);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener datos de contacto de interviniente por cliente",
                ex);
            return (null, null, null);
        }
    }

    /// <summary>
    /// Obtiene el IdIntervinientes de un cliente a partir de su identificador
    /// </summary>
    private async Task<Guid?> ObtenerIdIntervinienteDeClienteAsync(Guid idCliente, CancellationToken cancellationToken)
    {
        var cliente = await _clienteRepositorio.ObtenerPorIdAsync(idCliente, cancellationToken);

        if (cliente == null || cliente.IdIntervinientes == Guid.Empty)
        {
            return null;
        }

        return cliente.IdIntervinientes;
    }
}
