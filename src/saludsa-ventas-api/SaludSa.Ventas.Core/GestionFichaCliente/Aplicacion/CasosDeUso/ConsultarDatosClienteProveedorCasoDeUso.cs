using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar datos básicos del cliente para ser consumidos por el proveedor.
/// Obtiene la información desde las tablas Clientes.Intervinientes, Clientes.Clientes y Clientes.Contactos.
/// </summary>
public class ConsultarDatosClienteProveedorCasoDeUso : IConsultarDatosClienteProveedorCasoDeUso
{
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IContactoRepositorio _contactoRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="ConsultarDatosClienteProveedorCasoDeUso"/>.
    /// </summary>
    /// <param name="intervinienteRepositorio">Repositorio de intervinientes.</param>
    /// <param name="clienteRepositorio">Repositorio de clientes.</param>
    /// <param name="contactoRepositorio">Repositorio de contactos.</param>
    /// <param name="loggerEventGrid">Logger para registrar errores.</param>
    public ConsultarDatosClienteProveedorCasoDeUso(
        IIntervinienteRepositorio intervinienteRepositorio,
        IClienteRepositorio clienteRepositorio,
        IContactoRepositorio contactoRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _contactoRepositorio = contactoRepositorio ?? throw new ArgumentNullException(nameof(contactoRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<DatosClienteProveedorResponse?> EjecutarAsync(
        ConsultarDatosClienteProveedorRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            ArgumentNullException.ThrowIfNull(request);
        }

        if (string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
        {
            throw new ArgumentException("El NumeroIdentificacion es requerido.", nameof(request));
        }

        try
        {
            // Obtener interviniente por número de identificación
            var interviniente = await _intervinienteRepositorio.ObtenerPorNumeroIdentificacionAsync(
                request.NumeroIdentificacion.Trim(),
                cancellationToken);

            if (interviniente is null || !interviniente.Activo)
            {
                return null;
            }

            // Obtener cliente asociado al interviniente
            var cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(
                interviniente.IdIntervinientes,
                cancellationToken);

            if (cliente is null || !cliente.Activo)
            {
                return null;
            }

            // Obtener contactos activos del cliente
            var contactos = await _contactoRepositorio.ConsultarTodosAsync(
                cliente.IdClientes,
                new ConsultarContactosFiltros(),
                cancellationToken);

            var contactoPrincipal = contactos
                .Where(c => c.Activo)
                .OrderBy(c => c.Nombres)
                .FirstOrDefault();

            // Nombre a mostrar: cuando es empresa (RazonSocial con valor), usar razón social; si no, nombres y apellidos
            var nombreAMostrar = IntervinienteNombreHelper.ConstruirNombreCompleto(interviniente);

            // Si no hay contacto, usar datos del interviniente como fallback
            if (contactoPrincipal is null)
            {
                return new DatosClienteProveedorResponse(
                    nombreAMostrar,
                    interviniente.NumeroIdentificacion ?? string.Empty,
                    interviniente.CorreoElectronico,
                    interviniente.Telefono);
            }

            return new DatosClienteProveedorResponse(
                nombreAMostrar,
                interviniente.NumeroIdentificacion ?? string.Empty,
                contactoPrincipal.Correo,
                contactoPrincipal.Telefonos);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar datos del cliente para proveedor", ex);
            throw new ErrorOperacionException("Error al consultar datos del cliente para proveedor.", ex);
        }
    }
}

