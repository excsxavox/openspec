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

    /// <summary>
    /// Inicializa una nueva instancia de la clase VentaCompletaCargaHelper
    /// </summary>
    /// <param name="repositoriosCliente">Repositorios agrupados relacionados con clientes necesarios para cargar datos</param>
    /// <exception cref="ArgumentNullException">Se lanza cuando repositoriosCliente es null</exception>
    public VentaCompletaCargaHelper(RepositoriosCliente repositoriosCliente)
    {
        _repositoriosCliente = repositoriosCliente ?? throw new ArgumentNullException(nameof(repositoriosCliente));
    }

    /// <summary>
    /// Carga la información completa del titular de una venta
    /// Obtiene el cliente titular y su interviniente asociado, luego los mapea a un DTO
    /// </summary>
    /// <param name="idClienteTitular">Identificador único del cliente que actúa como titular</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>DTO con la información del titular si existe, null si no se encuentra el cliente o su interviniente</returns>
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
    /// Carga la información completa del contratante de una venta
    /// Obtiene el cliente contratante y su interviniente asociado, luego los mapea a un DTO
    /// </summary>
    /// <param name="idClienteContratante">Identificador único del cliente que actúa como contratante</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>DTO con la información del contratante si existe, null si no se encuentra el cliente o su interviniente</returns>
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
    /// Carga la información del interviniente responsable de la facturación
    /// Obtiene el interviniente de facturación y lo mapea a un DTO
    /// </summary>
    /// <param name="idIntervinienteFacturacion">Identificador único del interviniente responsable de la facturación</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>DTO con la información de facturación si existe, null si no se encuentra el interviniente</returns>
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
    /// Carga todos los contactos asociados al cliente contratante
    /// Consulta los contactos activos del contratante y los mapea a DTOs
    /// </summary>
    /// <param name="idClienteContratante">Identificador único del cliente contratante</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Lista de DTOs con los contactos del contratante, nunca null pero puede estar vacía si no hay contactos o ocurre un error</returns>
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
    /// Carga todos los inmuebles asociados a una venta
    /// Obtiene las entidades de inmuebles y las convierte a DTOs
    /// </summary>
    /// <param name="idVentas">Identificador único de la venta</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Lista de DTOs con los inmuebles de la venta, nunca null pero puede estar vacía si no hay inmuebles o ocurre un error</returns>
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
    /// Mapea una entidad Contacto del dominio de clientes a su DTO correspondiente
    /// Realiza la conversión de todos los campos de la entidad al DTO de aplicación
    /// </summary>
    /// <param name="contacto">Entidad Contacto del dominio de clientes a mapear</param>
    /// <returns>DTO con la información del contacto mapeada desde la entidad</returns>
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
    /// <summary>
    /// Repositorio para acceder a las operaciones relacionadas con inmuebles
    /// </summary>
    public IInmuebleRepositorio InmuebleRepositorio { get; }

    /// <summary>
    /// Repositorio para acceder a las operaciones relacionadas con clientes
    /// </summary>
    public IClienteRepositorio ClienteRepositorio { get; }

    /// <summary>
    /// Repositorio para acceder a las operaciones relacionadas con intervinientes
    /// </summary>
    public IIntervinienteRepositorio IntervinienteRepositorio { get; }

    /// <summary>
    /// Repositorio opcional para acceder a las operaciones relacionadas con métodos de pago de clientes
    /// Puede ser null si no está disponible en el contexto de inyección de dependencias
    /// </summary>
    public IMetodoPagoClienteRepositorio? MetodoPagoClienteRepositorio { get; }

    /// <summary>
    /// Repositorio para acceder a las operaciones relacionadas con contactos
    /// </summary>
    public IContactoRepositorio ContactoRepositorio { get; }

    /// <summary>
    /// Inicializa una nueva instancia de la clase RepositoriosCliente
    /// Agrupa los repositorios relacionados con clientes para facilitar su inyección y uso
    /// </summary>
    /// <param name="inmuebleRepositorio">Repositorio para acceder a los inmuebles</param>
    /// <param name="clienteRepositorio">Repositorio para acceder a los clientes</param>
    /// <param name="intervinienteRepositorio">Repositorio para acceder a los intervinientes</param>
    /// <param name="contactoRepositorio">Repositorio para acceder a los contactos</param>
    /// <param name="metodoPagoClienteRepositorio">Repositorio opcional para acceder a los métodos de pago de clientes</param>
    /// <exception cref="ArgumentNullException">Se lanza cuando alguno de los parámetros requeridos (inmuebleRepositorio, clienteRepositorio, intervinienteRepositorio o contactoRepositorio) es null</exception>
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
