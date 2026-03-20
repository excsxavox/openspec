using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

/// <summary>
/// Entidad que representa una dirección de cliente según el esquema Clientes_ClienteDireccion
/// </summary>
public class ClienteDireccion : EntidadAuditable
{
    public Guid IdClienteDireccion { get; private set; }
    public Guid IdClientes { get; private set; }
    public string IdCatTipoDireccion { get; private set; } = string.Empty; // Catálogo: TipoDireccion (Residencia, Trabajo, Facturacion, etc.)
    public string CallePrincipal { get; private set; } = string.Empty;
    public string? CalleSecundaria { get; private set; }
    public string NumeroCasa { get; private set; } = string.Empty;
    public string Sector { get; private set; } = string.Empty;
    public string? Referencia { get; private set; }

    /// <summary>
    /// Parroquia o subdivisión territorial (opcional).
    /// </summary>
    public string? Parroquia { get; private set; }

    /// <summary>
    /// Identificador del cliente/dirección en el sistema Affinity (nullable).
    /// </summary>
#pragma warning disable S1144 // Unused private types or members - Private setter required for EF Core mapping and test setup (reflection).
    public int? IdAffinity { get; private set; }
#pragma warning restore S1144
    // Navegación
    public Cliente Cliente { get; private set; } = null!;

    // Constructor privado para Entity Framework
    private ClienteDireccion() { }

    /// <summary>
    /// Constructor para crear una nueva dirección de cliente usando configuración
    /// </summary>
    public ClienteDireccion(
        Guid idClientes,
        ClienteDireccionConfiguracion configuracion,
        string usuarioAuditoria)
    {
        if (idClientes == Guid.Empty)
            throw new ArgumentException("El IdClientes no puede ser vacío", nameof(idClientes));
        ArgumentNullException.ThrowIfNull(configuracion);

        ValidarConfiguracionClienteDireccion(configuracion);

        IdClienteDireccion = Guid.NewGuid();
        IdClientes = idClientes;
        IdCatTipoDireccion = configuracion.IdCatTipoDireccion;
        CallePrincipal = configuracion.CallePrincipal.Trim();
        CalleSecundaria = configuracion.CalleSecundaria?.Trim();
        NumeroCasa = configuracion.NumeroCasa.Trim();
        Sector = configuracion.Sector.Trim();
        Referencia = configuracion.Referencia?.Trim();
        Parroquia = configuracion.Parroquia?.Trim();

        MarcarCreacion(usuarioAuditoria);
    }

    private static void ValidarConfiguracionClienteDireccion(ClienteDireccionConfiguracion configuracion)
    {
        if (string.IsNullOrWhiteSpace(configuracion.IdCatTipoDireccion))
            throw new ArgumentException("El IdCatTipoDireccion es requerido", nameof(configuracion));
        if (string.IsNullOrWhiteSpace(configuracion.CallePrincipal))
            throw new ArgumentException("La calle principal es requerida", nameof(configuracion));
        if (string.IsNullOrWhiteSpace(configuracion.NumeroCasa))
            throw new ArgumentException("El número de casa es requerido", nameof(configuracion));
        if (string.IsNullOrWhiteSpace(configuracion.Sector))
            throw new ArgumentException("El sector es requerido", nameof(configuracion));
    }

    /// <summary>
    /// Actualiza los datos de la dirección usando configuración
    /// </summary>
    public void Actualizar(ClienteDireccionConfiguracion configuracion, string usuarioAuditoria)
    {
        ArgumentNullException.ThrowIfNull(configuracion);

        ValidarConfiguracionClienteDireccion(configuracion);

        IdCatTipoDireccion = configuracion.IdCatTipoDireccion;
        CallePrincipal = configuracion.CallePrincipal.Trim();
        CalleSecundaria = configuracion.CalleSecundaria?.Trim();
        NumeroCasa = configuracion.NumeroCasa.Trim();
        Sector = configuracion.Sector.Trim();
        Referencia = configuracion.Referencia?.Trim();
        Parroquia = configuracion.Parroquia?.Trim();

        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Realiza soft delete de la dirección
    /// </summary>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    /// <summary>
    /// Configuración para crear/actualizar una dirección de cliente
    /// Agrupa los parámetros relacionados para reducir la complejidad del constructor
    /// </summary>
    public class ClienteDireccionConfiguracion
    {
        public string IdCatTipoDireccion { get; set; } = string.Empty;
        public string CallePrincipal { get; set; } = string.Empty;
        public string? CalleSecundaria { get; set; }
        public string NumeroCasa { get; set; } = string.Empty;
        public string Sector { get; set; } = string.Empty;
        public string? Referencia { get; set; }
        public string? Parroquia { get; set; }
    }
}
