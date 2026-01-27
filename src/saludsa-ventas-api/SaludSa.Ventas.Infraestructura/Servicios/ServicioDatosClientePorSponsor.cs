using System.Linq;
using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de dominio para obtener datos de clientes agrupados por sponsor
/// </summary>
public class ServicioDatosClientePorSponsor : IServicioDatosClientePorSponsor
{
    private readonly VentasDbContext _context;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IContactoRepositorio _contactoRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ServicioDatosClientePorSponsor(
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

    public async Task<IEnumerable<DatosClientePorSponsor>> ObtenerDatosAsync(
        string? numeroIdentificacion,
        Guid? idSponsor,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(numeroIdentificacion))
            {
                return await ObtenerDatosPorNumeroIdentificacionAsync(
                    numeroIdentificacion, idSponsor, cancellationToken);
            }

            return await ObtenerDatosTodosIntervinientesAsync(idSponsor, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener datos de cliente por sponsor",
                ex,
                new Dictionary<string, string>
                {
                    { "NumeroIdentificacion", numeroIdentificacion ?? "null" },
                    { "IdSponsor", idSponsor?.ToString() ?? "null" },
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Obtiene datos de cliente por número de identificación
    /// </summary>
    private async Task<IEnumerable<DatosClientePorSponsor>> ObtenerDatosPorNumeroIdentificacionAsync(
        string numeroIdentificacion,
        Guid? idSponsor,
        CancellationToken cancellationToken)
    {
        var interviniente = await _intervinienteRepositorio.ObtenerPorNumeroIdentificacionAsync(
            numeroIdentificacion.Trim(), cancellationToken);

        if (interviniente == null || !interviniente.Activo)
        {
            return Enumerable.Empty<DatosClientePorSponsor>();
        }

        // Aplicar filtro por sponsor si se proporciona
        if (idSponsor.HasValue && interviniente.IdCompania != idSponsor.Value)
        {
            return Enumerable.Empty<DatosClientePorSponsor>();
        }

        var datos = await ConstruirDatosClientePorSponsorAsync(interviniente, cancellationToken);

        return datos != null
            ? new List<DatosClientePorSponsor> { datos }
            : Enumerable.Empty<DatosClientePorSponsor>();
    }

    /// <summary>
    /// Obtiene datos de todos los intervinientes que cumplan con los filtros
    /// </summary>
    private async Task<IEnumerable<DatosClientePorSponsor>> ObtenerDatosTodosIntervinientesAsync(
        Guid? idSponsor,
        CancellationToken cancellationToken)
    {
        var query = _context.Intervinientes
            .AsNoTracking()
            .Where(i => i.Activo);

        if (idSponsor.HasValue)
        {
            query = query.Where(i => i.IdCompania == idSponsor.Value);
        }

        var intervinientes = await query.ToListAsync(cancellationToken);
        var resultados = new List<DatosClientePorSponsor>();

        foreach (var interviniente in intervinientes)
        {
            var datos = await ConstruirDatosClientePorSponsorAsync(interviniente, cancellationToken);

            if (datos != null)
            {
                resultados.Add(datos);
            }
        }

        return resultados;
    }

    private async Task<DatosClientePorSponsor?> ConstruirDatosClientePorSponsorAsync(
        Interviniente interviniente,
        CancellationToken cancellationToken)
    {
        // Obtener cliente asociado al interviniente
        var cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(
            interviniente.IdIntervinientes, cancellationToken);
        if (cliente == null || !cliente.Activo)
        {
            return null;
        }
        // Obtener contactos del cliente
        var contactos = await _contactoRepositorio.ConsultarTodosAsync(
            cliente.IdClientes,
            new ConsultarContactosFiltros(),
            cancellationToken);

        var contactosActivos = contactos.Where(c => c.Activo).ToList();
        // Construir ubicación desde provincia y ciudad
        var ubicacion = ConstruirUbicacion(interviniente.IdCatProvincia, interviniente.IdCatCiudad);
        // Obtener nombre del sponsor (por ahora usar el ID, se puede mejorar consultando catálogo)
        var nombreSponsor = ObtenerNombreSponsorAsync(interviniente.IdCompania);
        // Construir lista de contactos del dominio
        // Cada contacto puede tener múltiples teléfonos, pero los agrupamos por tipo de contacto
        var contactosDominio = contactosActivos.SelectMany(c => ExpandirContactosPorTelefono(c)).ToList();
        return new DatosClientePorSponsor
        {
            IdSponsor = interviniente.IdCompania,
            NombreSponsor = nombreSponsor,
            NumeroIdentificacion = interviniente.NumeroIdentificacion ?? string.Empty,
            Ubicacion = ubicacion,
            Email = interviniente.CorreoElectronico,
            Contactos = contactosDominio
        };
    }

    private static string ConstruirUbicacion(string? idCatProvincia, string? idCatCiudad)
    {
        // Por ahora retornar un formato básico
        // En el futuro se puede consultar el catálogo para obtener nombres reales
        var provincia = !string.IsNullOrWhiteSpace(idCatProvincia) ? idCatProvincia : "N/A";
        var ciudad = !string.IsNullOrWhiteSpace(idCatCiudad) ? idCatCiudad : "N/A";
        return $"{ciudad}, {provincia} - Ecuador";
    }

    private static string ObtenerNombreSponsorAsync(Guid idCompania)
    {
        // Por ahora retornar un nombre genérico basado en el ID
        // En el futuro se puede consultar el catálogo de empresas vía gRPC
        // o tener una tabla de sponsors en la base de datos
        return $"Sponsor {idCompania.ToString().Substring(0, 8)}";
    }

    /// <summary>
    /// Expande un contacto en múltiples contactos si tiene varios teléfonos
    /// </summary>
    private List<ContactoClienteDominio> ExpandirContactosPorTelefono(Contacto contacto)
    {
        var contactos = new List<ContactoClienteDominio>();
        // Parsear el JSON de teléfonos
        var (telefono1, telefono2, telefono3) = TelefonosJsonHelper.ParsearTelefonos(contacto.Telefonos, _loggerEventGrid);
        // Crear un contacto por cada teléfono disponible
        if (!string.IsNullOrWhiteSpace(telefono1))
        {
            contactos.Add(new ContactoClienteDominio
            {
                TipoContacto = contacto.IdCatTipoContacto,
                Telefono = telefono1,
                Telefono2 = telefono2,
                Telefono3 = telefono3
            });
        }
        else if (!string.IsNullOrWhiteSpace(telefono2))
        {
            // Si no hay telefono1 pero hay telefono2, usar telefono2 como principal
            contactos.Add(new ContactoClienteDominio
            {
                TipoContacto = contacto.IdCatTipoContacto,
                Telefono = telefono2,
                Telefono2 = telefono3,
                Telefono3 = null
            });
        }
        else if (!string.IsNullOrWhiteSpace(telefono3))
        {
            // Si solo hay telefono3, usarlo como principal
            contactos.Add(new ContactoClienteDominio
            {
                TipoContacto = contacto.IdCatTipoContacto,
                Telefono = telefono3,
                Telefono2 = null,
                Telefono3 = null
            });
        }

        return contactos;
    }
}
