using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using EntidadesCliente = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;

/// <summary>
/// Helper para cargar datos relacionados con ventas completas
/// Reduce duplicación entre casos de uso
/// </summary>
public class VentaCompletaCargaHelper
{
    private readonly RepositoriosCliente _repositoriosCliente;

    public VentaCompletaCargaHelper(RepositoriosCliente repositoriosCliente)
    {
        _repositoriosCliente = repositoriosCliente ?? throw new ArgumentNullException(nameof(repositoriosCliente));
    }

    /// <summary>
    /// Carga la información del titular
    /// </summary>
    public async Task<TitularDto?> CargarTitularAsync(
        Guid idClienteTitular,
        CancellationToken cancellationToken)
    {
        try
        {
            var clienteTitular = await _repositoriosCliente.ClienteRepositorio.ObtenerPorIdAsync(
                idClienteTitular,
                cancellationToken);

            if (clienteTitular == null)
                return null;

            var intervinienteTitular = await _repositoriosCliente.IntervinienteRepositorio.ObtenerPorIdAsync(
                clienteTitular.IdIntervinientes,
                cancellationToken);

            if (intervinienteTitular == null)
                return null;

            return VentaCompletaHelper.CrearTitularDto(clienteTitular, intervinienteTitular);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Carga la información del contratante
    /// </summary>
    public async Task<ContratanteDto?> CargarContratanteAsync(
        Guid idClienteContratante,
        CancellationToken cancellationToken)
    {
        try
        {
            var clienteContratante = await _repositoriosCliente.ClienteRepositorio.ObtenerPorIdAsync(
                idClienteContratante,
                cancellationToken);

            if (clienteContratante == null)
                return null;

            var intervinienteContratante = await _repositoriosCliente.IntervinienteRepositorio.ObtenerPorIdAsync(
                clienteContratante.IdIntervinientes,
                cancellationToken);

            if (intervinienteContratante == null)
                return null;

            return VentaCompletaHelper.CrearContratanteDto(clienteContratante, intervinienteContratante);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Carga la información del facturador
    /// </summary>
    public async Task<FacturacionDto?> CargarFacturacionAsync(
        Guid idIntervinienteFacturacion,
        CancellationToken cancellationToken)
    {
        try
        {
            var intervinienteFacturacion = await _repositoriosCliente.IntervinienteRepositorio.ObtenerPorIdAsync(
                idIntervinienteFacturacion,
                cancellationToken);

            if (intervinienteFacturacion == null)
                return null;

            return VentaCompletaHelper.CrearFacturacionDto(intervinienteFacturacion);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Carga los contactos del contratante
    /// </summary>
    public async Task<List<ContactoDto>> CargarContactosAsync(
        Guid idClienteContratante,
        CancellationToken cancellationToken)
    {
        try
        {
            var contactos = await _repositoriosCliente.ContactoRepositorio.ConsultarTodosAsync(
                idClienteContratante,
                new ConsultarContactosFiltros(),
                cancellationToken);

            return contactos.Select(VentaCompletaCargaHelper.MapearContactoADto).ToList();
        }
        catch (Exception)
        {
            return new List<ContactoDto>();
        }
    }

    /// <summary>
    /// Carga los inmuebles de una venta
    /// </summary>
    public async Task<List<InmuebleDto>> CargarInmueblesAsync(
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        try
        {
            var inmueblesEntidades = await _repositoriosCliente.InmuebleRepositorio.ObtenerTodosPorIdVentasAsync(
                idVentas,
                cancellationToken);

            return inmueblesEntidades.Select(VentaCompletaHelper.ConvertirInmuebleADto).ToList();
        }
        catch (Exception)
        {
            return new List<InmuebleDto>();
        }
    }

    /// <summary>
    /// Mapea una entidad Contacto a ContactoDto
    /// </summary>
    public static ContactoDto MapearContactoADto(EntidadesCliente.Contacto contacto)
    {
        return new ContactoDto(
            IdContactos: contacto.IdContactos,
            IdClientes: contacto.IdClientes,
            IdCatTipoContacto: contacto.IdCatTipoContacto,
            Identificacion: contacto.Identificacion,
            Nombres: contacto.Nombres,
            Apellidos: contacto.Apellidos,
            Correo: contacto.Correo,
            Telefonos: contacto.Telefonos,
            Activo: contacto.Activo,
            FechaCreacion: contacto.FechaCreacion,
            FechaModificacion: contacto.FechaModificacion,
            FechaEliminacion: contacto.FechaEliminacion,
            UsuarioCreacion: contacto.UsuarioCreacion,
            UsuarioModificacion: contacto.UsuarioModificacion,
            UsuarioEliminacion: contacto.UsuarioEliminacion);
    }
}

/// <summary>
/// Agrupa los repositorios relacionados con clientes para reducir parámetros del constructor
/// </summary>
public class RepositoriosCliente
{
    public IInmuebleRepositorio InmuebleRepositorio { get; }
    public IClienteRepositorio ClienteRepositorio { get; }
    public IIntervinienteRepositorio IntervinienteRepositorio { get; }
    public IMetodoPagoClienteRepositorio? MetodoPagoClienteRepositorio { get; }
    public IContactoRepositorio ContactoRepositorio { get; }

    public RepositoriosCliente(
        IInmuebleRepositorio inmuebleRepositorio,
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        IContactoRepositorio contactoRepositorio,
        IMetodoPagoClienteRepositorio? metodoPagoClienteRepositorio = null)
    {
        InmuebleRepositorio = inmuebleRepositorio ?? throw new ArgumentNullException(nameof(inmuebleRepositorio));
        ClienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        IntervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        ContactoRepositorio = contactoRepositorio ?? throw new ArgumentNullException(nameof(contactoRepositorio));
        MetodoPagoClienteRepositorio = metodoPagoClienteRepositorio;
    }
}
