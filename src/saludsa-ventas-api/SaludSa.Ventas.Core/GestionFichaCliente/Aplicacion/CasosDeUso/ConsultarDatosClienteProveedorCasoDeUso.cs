using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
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
    private static class MensajesLogging
    {
        public const string ErrorConsultarDatosCliente = "Error al consultar datos del cliente para proveedor";
        public const string ErrorObtenerContactoVentaCliente = "Error al obtener contacto de venta por IdContratoAffinity";
    }

    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IContactoRepositorio _contactoRepositorio;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="ConsultarDatosClienteProveedorCasoDeUso"/>.
    /// </summary>
    /// <param name="intervinienteRepositorio">Repositorio de intervinientes.</param>
    /// <param name="clienteRepositorio">Repositorio de clientes.</param>
    /// <param name="contactoRepositorio">Repositorio de contactos.</param>
    /// <param name="ventaRepositorio">Repositorio de ventas.</param>
    /// <param name="loggerEventGrid">Logger para registrar errores.</param>
    public ConsultarDatosClienteProveedorCasoDeUso(
        IIntervinienteRepositorio intervinienteRepositorio,
        IClienteRepositorio clienteRepositorio,
        IContactoRepositorio contactoRepositorio,
        IVentaRepositorio ventaRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _contactoRepositorio = contactoRepositorio ?? throw new ArgumentNullException(nameof(contactoRepositorio));
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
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
            _loggerEventGrid.Error(MensajesLogging.ErrorConsultarDatosCliente, ex);
            throw new ErrorOperacionException(MensajesLogging.ErrorConsultarDatosCliente, ex);
        }
    }

    /// <inheritdoc />
    public async Task<ContactoVentaClienteResponse?> ObtenerContactoVentaClienteAsync(
        long idContratoAffinity,
        CancellationToken cancellationToken = default)
    {
        if (idContratoAffinity <= 0)
        {
            throw new ArgumentException("El IdContratoAffinity debe ser mayor a 0.", nameof(idContratoAffinity));
        }

        try
        {
            var venta = await _ventaRepositorio.ObtenerPorIdContratoAffinityAsync(idContratoAffinity, cancellationToken);
            if (venta is null)
            {
                return null;
            }

            var cliente = await _clienteRepositorio.ObtenerPorIdAsync(venta.IdClienteTipoTitular, cancellationToken);
            if (cliente is null || !cliente.Activo)
            {
                return null;
            }

            var contactos = await _contactoRepositorio.ConsultarTodosAsync(
                cliente.IdClientes,
                new ConsultarContactosFiltros(),
                cancellationToken);

            var contactosActivos = contactos.Where(c => c.Activo).ToList();
            if (contactosActivos.Count == 0)
            {
                return null;
            }

            var contactoPrincipal = contactosActivos
                .OrderBy(c => c.Nombres)
                .First();

            return new ContactoVentaClienteResponse(
                idContratoAffinity,
                contactoPrincipal.Correo ?? string.Empty,
                contactoPrincipal.Telefonos ?? string.Empty);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(MensajesLogging.ErrorObtenerContactoVentaCliente, ex);
            throw new ErrorOperacionException(MensajesLogging.ErrorObtenerContactoVentaCliente, ex);
        }
    }
}

