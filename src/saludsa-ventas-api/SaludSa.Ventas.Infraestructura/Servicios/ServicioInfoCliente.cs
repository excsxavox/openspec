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
            Interviniente? interviniente = null;
            Cliente? cliente = null;

            // Buscar por número de identificación
            if (!string.IsNullOrWhiteSpace(numeroIdentificacion))
            {
                interviniente = await _intervinienteRepositorio.ObtenerPorNumeroIdentificacionAsync(
                    numeroIdentificacion.Trim(), cancellationToken);

                if (interviniente != null && interviniente.Activo)
                {
                    cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(
                        interviniente.IdIntervinientes, cancellationToken);
                }
            }
            // Buscar por ID de cliente
            else if (idCliente.HasValue)
            {
                cliente = await _clienteRepositorio.ObtenerPorIdAsync(
                    idCliente.Value, cancellationToken);

                if (cliente != null && cliente.Activo)
                {
                    interviniente = await _intervinienteRepositorio.ObtenerPorIdAsync(
                        cliente.IdIntervinientes, cancellationToken);
                }
            }

            if (interviniente == null || cliente == null || !cliente.Activo)
            {
                return null;
            }

            // Obtener contactos
            var contactos = await _contactoRepositorio.ConsultarTodosAsync(
                cliente.IdClientes,
                new ConsultarContactosFiltros(),
                cancellationToken);

            var contactosActivos = contactos.Where(c => c.Activo).ToList();

            // Obtener direcciones
            var direcciones = await _context.ClienteDirecciones
                .AsNoTracking()
                .Where(d => d.IdClientes == cliente.IdClientes && d.Activo)
                .ToListAsync(cancellationToken);

            var direccionDomicilio = direcciones
                .FirstOrDefault(d => d.IdCatTipoDireccion.Contains("RESIDENCIA", StringComparison.OrdinalIgnoreCase) ||
                                     d.IdCatTipoDireccion.Contains("DOMICILIO", StringComparison.OrdinalIgnoreCase));

            var direccionLaboral = direcciones
                .FirstOrDefault(d => d.IdCatTipoDireccion.Contains("TRABAJO", StringComparison.OrdinalIgnoreCase) ||
                                     d.IdCatTipoDireccion.Contains("LABORAL", StringComparison.OrdinalIgnoreCase));

            return new InfoClienteDominio
            {
                IdInterviniente = interviniente.IdIntervinientes,
                Nombres = interviniente.Nombres,
                Apellidos = interviniente.Apellidos,
                NumeroIdentificacion = interviniente.NumeroIdentificacion ?? string.Empty,
                IdCatProvincia = interviniente.IdCatProvincia,
                IdCatCiudad = interviniente.IdCatCiudad,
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
                Contactos = contactosActivos.Select(c =>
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
                }).ToList(),
                DireccionDomicilio = direccionDomicilio != null ? new DireccionDominio
                {
                    CallePrincipal = direccionDomicilio.CallePrincipal,
                    CalleSecundaria = direccionDomicilio.CalleSecundaria,
                    NumeroCasa = direccionDomicilio.NumeroCasa,
                    Sector = direccionDomicilio.Sector,
                    Referencia = direccionDomicilio.Referencia
                } : null,
                DireccionLaboral = direccionLaboral != null ? new DireccionDominio
                {
                    CallePrincipal = direccionLaboral.CallePrincipal,
                    CalleSecundaria = direccionLaboral.CalleSecundaria,
                    NumeroCasa = direccionLaboral.NumeroCasa,
                    Sector = direccionLaboral.Sector,
                    Referencia = direccionLaboral.Referencia
                } : null
            };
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
}
