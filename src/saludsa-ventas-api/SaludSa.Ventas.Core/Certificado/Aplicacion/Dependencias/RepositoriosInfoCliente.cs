using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Dependencias;

/// <summary>
/// Dependencias agrupadas de repositorios para ConsultarInfoClienteCasoDeUso.
/// Sigue el patrón de agrupación de dependencias para cumplir la regla S107 (máximo 7 parámetros).
/// </summary>
public class RepositoriosInfoCliente
{
    /// <summary>
    /// Repositorio de intervinientes.
    /// </summary>
    public IIntervinienteRepositorio IntervinienteRepositorio { get; }

    /// <summary>
    /// Repositorio de clientes.
    /// </summary>
    public IClienteRepositorio ClienteRepositorio { get; }

    /// <summary>
    /// Repositorio de contactos.
    /// </summary>
    public IContactoRepositorio ContactoRepositorio { get; }

    /// <summary>
    /// Repositorio de direcciones de cliente.
    /// </summary>
    public IClienteDireccionRepositorio ClienteDireccionRepositorio { get; }

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="RepositoriosInfoCliente"/>.
    /// </summary>
    /// <param name="intervinienteRepositorio">Repositorio de intervinientes.</param>
    /// <param name="clienteRepositorio">Repositorio de clientes.</param>
    /// <param name="contactoRepositorio">Repositorio de contactos.</param>
    /// <param name="clienteDireccionRepositorio">Repositorio de direcciones de cliente.</param>
    public RepositoriosInfoCliente(
        IIntervinienteRepositorio intervinienteRepositorio,
        IClienteRepositorio clienteRepositorio,
        IContactoRepositorio contactoRepositorio,
        IClienteDireccionRepositorio clienteDireccionRepositorio)
    {
        IntervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        ClienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        ContactoRepositorio = contactoRepositorio ?? throw new ArgumentNullException(nameof(contactoRepositorio));
        ClienteDireccionRepositorio = clienteDireccionRepositorio ?? throw new ArgumentNullException(nameof(clienteDireccionRepositorio));
    }
}
