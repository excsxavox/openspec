using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;
using SaludSa.Ventas.Infraestructura.DbContext;
using Cliente = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;
using Interviniente = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Interviniente;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de dominio para obtener información completa del cliente
/// </summary>
public class ServicioInfoCliente : IServicioInfoCliente
{
    private readonly VentasDbContext _context;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IContactoRepositorio _contactoRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ServicioInfoCliente(
        VentasDbContext context,
        IIntervinienteRepositorio intervinienteRepositorio,
        IClienteRepositorio clienteRepositorio,
        IContactoRepositorio contactoRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _contactoRepositorio = contactoRepositorio ?? throw new ArgumentNullException(nameof(contactoRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<InfoClienteDominio?> ObtenerInfoAsync(
        string? numeroIdentificacion,
        Guid? idCliente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var (interviniente, cliente) = await ObtenerIntervinienteYClienteAsync(
                numeroIdentificacion, idCliente, cancellationToken);

            if (interviniente == null || cliente == null)
            {
                return null;
            }

            var contactos = await ObtenerContactosAsync(cliente.IdClientes, cancellationToken);
            // ClienteDirecciones: No se consulta, se envía vacío
            // var direcciones = await ObtenerDireccionesAsync(cliente.IdClientes, cancellationToken);
            var direcciones = new List<ClienteDireccion>(); // Lista vacía

            return ConstruirInfoClienteDominio(interviniente, cliente, contactos, direcciones);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener información del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { "NumeroIdentificacion", numeroIdentificacion ?? "null" },
                    { "IdCliente", idCliente?.ToString() ?? "null" },
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Obtiene el interviniente y cliente según los parámetros proporcionados
    /// </summary>
    private async Task<(Interviniente? Interviniente, Cliente? Cliente)> ObtenerIntervinienteYClienteAsync(
        string? numeroIdentificacion,
        Guid? idCliente,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(numeroIdentificacion))
        {
            return await ObtenerPorNumeroIdentificacionAsync(numeroIdentificacion, cancellationToken);
        }

        if (idCliente.HasValue)
        {
            return await ObtenerPorIdClienteAsync(idCliente.Value, cancellationToken);
        }

        return (null, null);
    }

    /// <summary>
    /// Obtiene interviniente y cliente por número de identificación
    /// </summary>
    private async Task<(Interviniente? Interviniente, Cliente? Cliente)> ObtenerPorNumeroIdentificacionAsync(
        string numeroIdentificacion,
        CancellationToken cancellationToken)
    {
        var interviniente = await _intervinienteRepositorio.ObtenerPorNumeroIdentificacionAsync(
            numeroIdentificacion.Trim(), cancellationToken);

        if (interviniente == null || !interviniente.Activo)
        {
            return (null, null);
        }

        var cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(
            interviniente.IdIntervinientes, cancellationToken);

        if (cliente == null || !cliente.Activo)
        {
            return (null, null);
        }

        return (interviniente, cliente);
    }

    /// <summary>
    /// Obtiene interviniente y cliente por ID de cliente
    /// </summary>
    private async Task<(Interviniente? Interviniente, Cliente? Cliente)> ObtenerPorIdClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken)
    {
        var cliente = await _clienteRepositorio.ObtenerPorIdAsync(idCliente, cancellationToken);

        if (cliente == null || !cliente.Activo)
        {
            return (null, null);
        }

        var interviniente = await _intervinienteRepositorio.ObtenerPorIdAsync(
            cliente.IdIntervinientes, cancellationToken);

        return (interviniente, cliente);
    }

    /// <summary>
    /// Obtiene los contactos activos del cliente
    /// </summary>
    private async Task<List<Contacto>> ObtenerContactosAsync(
        Guid idCliente,
        CancellationToken cancellationToken)
    {
        var contactos = await _contactoRepositorio.ConsultarTodosAsync(
            idCliente,
            new ConsultarContactosFiltros(),
            cancellationToken);

        return contactos.Where(c => c.Activo).ToList();
    }

    /// <summary>
    /// Obtiene las direcciones activas del cliente
    /// </summary>
    private async Task<List<ClienteDireccion>> ObtenerDireccionesAsync(
        Guid idCliente,
        CancellationToken cancellationToken)
    {
        return await _context.ClienteDirecciones
            .AsNoTracking()
            .Where(d => d.IdClientes == idCliente && d.Activo)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Construye el objeto InfoClienteDominio desde las entidades obtenidas
    /// </summary>
    private InfoClienteDominio ConstruirInfoClienteDominio(
        Interviniente interviniente,
        Cliente cliente,
        List<Contacto> contactos,
        List<ClienteDireccion> direcciones)
    {
        var direccionDomicilio = ObtenerDireccionPorTipo(direcciones, "RESIDENCIA", "DOMICILIO");
        var direccionLaboral = ObtenerDireccionPorTipo(direcciones, "TRABAJO", "LABORAL");

        return new InfoClienteDominio
        {
            IdInterviniente = interviniente.IdIntervinientes,
            Nombres = interviniente.Nombres,
            Apellidos = interviniente.Apellidos,
            NumeroIdentificacion = interviniente.NumeroIdentificacion ?? string.Empty,
            IdCatProvincia = interviniente.IdCatProvincia ?? string.Empty,
            IdCatCiudad = interviniente.IdCatCiudad ?? string.Empty,
            CorreoElectronico = interviniente.CorreoElectronico,
            IdCliente = cliente.IdClientes,
            IdCatGenero = cliente.IdCatGenero,
            IdCatEstadoCivil = cliente.IdCatEstadoCivil,
            IdCatNacionalidad = cliente.IdCatNacionalidad,
            IdCatProvinciaNacimiento = cliente.IdCatProvinciaNacimiento,
            FechaNacimiento = cliente.FechaNacimiento,
            IdCatProvinciaResidencia = cliente.IdCatProvinciaResidencia,
            IdCatCiudadResidencia = cliente.IdCatCiudadResidencia,
            IdCatProvinciaTrabajo = cliente.IdCatProvinciaTrabajo,
            IdCatCiudadTrabajo = cliente.IdCatCiudadTrabajo,
            Contactos = ConstruirContactosInfo(contactos),
            DireccionDomicilio = ConstruirDireccionDominio(direccionDomicilio),
            DireccionLaboral = ConstruirDireccionDominio(direccionLaboral)
        };
    }

    /// <summary>
    /// Obtiene una dirección por tipo (busca por palabras clave)
    /// </summary>
    private static ClienteDireccion? ObtenerDireccionPorTipo(
        List<ClienteDireccion> direcciones,
        params string[] tipos)
    {
        return direcciones.FirstOrDefault(d =>
            tipos.Any(tipo => d.IdCatTipoDireccion.Contains(tipo, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>
    /// Construye la lista de ContactoInfoDominio desde los contactos
    /// </summary>
    private List<ContactoInfoDominio> ConstruirContactosInfo(List<Contacto> contactos)
    {
        return contactos.Select(c =>
        {
            var (telefono1, telefono2, telefono3) = TelefonosJsonHelper.ParsearTelefonos(c.Telefonos, _loggerEventGrid);
            return new ContactoInfoDominio
            {
                IdContacto = c.IdContactos,
                IdCatTipoContacto = c.IdCatTipoContacto,
                Telefono = telefono1 ?? string.Empty,
                Telefono2 = telefono2,
                Telefono3 = telefono3
            };
        }).ToList();
    }

    /// <summary>
    /// Construye un DireccionDominio desde ClienteDireccion
    /// </summary>
    private static DireccionDominio? ConstruirDireccionDominio(ClienteDireccion? direccion)
    {
        if (direccion == null)
        {
            return null;
        }

        return new DireccionDominio
        {
            CallePrincipal = direccion.CallePrincipal,
            CalleSecundaria = direccion.CalleSecundaria,
            NumeroCasa = direccion.NumeroCasa,
            Sector = direccion.Sector,
            Referencia = direccion.Referencia
        };
    }
}
