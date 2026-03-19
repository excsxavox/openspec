using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Agrupa los repositorios de dominio cliente usados por <see cref="CasosDeUso.CrearVentaConClienteCasoDeUso"/>.
/// </summary>
public sealed class CrearVentaConClienteRepositoriosCliente
{
    /// <summary>
    /// Inicializa el agregador con los repositorios requeridos.
    /// </summary>
    public CrearVentaConClienteRepositoriosCliente(
        IIntervinienteRepositorio intervinienteRepositorio,
        IClienteRepositorio clienteRepositorio,
        IContactoRepositorio contactoRepositorio)
    {
        IntervinienteRepositorio = intervinienteRepositorio
            ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        ClienteRepositorio = clienteRepositorio
            ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        ContactoRepositorio = contactoRepositorio
            ?? throw new ArgumentNullException(nameof(contactoRepositorio));
    }

    /// <summary>Repositorio de intervinientes.</summary>
    public IIntervinienteRepositorio IntervinienteRepositorio { get; }

    /// <summary>Repositorio de clientes.</summary>
    public IClienteRepositorio ClienteRepositorio { get; }

    /// <summary>Repositorio de contactos.</summary>
    public IContactoRepositorio ContactoRepositorio { get; }
}
