using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

/// <summary>
/// Entidad que representa una persona según el esquema Clientes_Personas
/// </summary>
public class Persona : EntidadAuditable
{
    public Guid IdPersonas { get; private set; }
    public Guid IdCompania { get; private set; }
    public string IdCatTipoIdentificacion { get; private set; } = string.Empty;
    public string NumeroIdentificacion { get; private set; } = string.Empty;
    public string Nombres { get; private set; } = string.Empty;
    public string Apellidos { get; private set; } = string.Empty;
    public string IdCatProvincia { get; private set; } = string.Empty;
    public string IdCatCiudad { get; private set; } = string.Empty;
    public string Direccion { get; private set; } = string.Empty;
    public string Telefono { get; private set; } = string.Empty;
    public string? Celular { get; private set; }
    public string CorreoElectronico { get; private set; } = string.Empty;

    // Navegación
    public Cliente? Cliente { get; private set; }

    // Constructor privado para Entity Framework
    private Persona() { }

    /// <summary>
    /// Constructor para crear una nueva persona
    /// </summary>
    public Persona(
        Guid idCompania,
        string idCatTipoIdentificacion,
        string numeroIdentificacion,
        string nombres,
        string apellidos,
        string idCatProvincia,
        string idCatCiudad,
        string direccion,
        string telefono,
        string? celular,
        string correoElectronico,
        string usuarioAuditoria)
    {
        if (idCompania == Guid.Empty)
            throw new ArgumentException("El IdCompania no puede ser vacío", nameof(idCompania));
        if (string.IsNullOrWhiteSpace(idCatTipoIdentificacion))
            throw new ArgumentException("El IdCatTipoIdentificacion no puede ser vacío", nameof(idCatTipoIdentificacion));
        if (string.IsNullOrWhiteSpace(numeroIdentificacion))
            throw new ArgumentException("El número de identificación es requerido", nameof(numeroIdentificacion));
        if (string.IsNullOrWhiteSpace(nombres))
            throw new ArgumentException("Los nombres son requeridos", nameof(nombres));
        if (string.IsNullOrWhiteSpace(apellidos))
            throw new ArgumentException("Los apellidos son requeridos", nameof(apellidos));
        if (string.IsNullOrWhiteSpace(idCatProvincia))
            throw new ArgumentException("El IdCatProvincia no puede ser vacío", nameof(idCatProvincia));
        if (string.IsNullOrWhiteSpace(idCatCiudad))
            throw new ArgumentException("El IdCatCiudad no puede ser vacío", nameof(idCatCiudad));
        if (string.IsNullOrWhiteSpace(correoElectronico))
            throw new ArgumentException("El correo electrónico es requerido", nameof(correoElectronico));

        IdPersonas = Guid.NewGuid();
        IdCompania = idCompania;
        IdCatTipoIdentificacion = idCatTipoIdentificacion;
        NumeroIdentificacion = numeroIdentificacion.Trim();
        Nombres = nombres.Trim();
        Apellidos = apellidos.Trim();
        IdCatProvincia = idCatProvincia;
        IdCatCiudad = idCatCiudad;
        Direccion = direccion?.Trim() ?? string.Empty;
        Telefono = telefono?.Trim() ?? string.Empty;
        Celular = celular?.Trim();
        CorreoElectronico = correoElectronico.Trim();

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los datos de la persona
    /// </summary>
    public void Actualizar(
        Guid idCompania,
        string idCatTipoIdentificacion,
        string numeroIdentificacion,
        string nombres,
        string apellidos,
        string idCatProvincia,
        string idCatCiudad,
        string direccion,
        string telefono,
        string? celular,
        string correoElectronico,
        string usuarioAuditoria)
    {
        if (idCompania == Guid.Empty)
            throw new ArgumentException("El IdCompania no puede ser vacío", nameof(idCompania));
        if (string.IsNullOrWhiteSpace(idCatTipoIdentificacion))
            throw new ArgumentException("El IdCatTipoIdentificacion no puede ser vacío", nameof(idCatTipoIdentificacion));
        if (string.IsNullOrWhiteSpace(numeroIdentificacion))
            throw new ArgumentException("El número de identificación es requerido", nameof(numeroIdentificacion));
        if (string.IsNullOrWhiteSpace(nombres))
            throw new ArgumentException("Los nombres son requeridos", nameof(nombres));
        if (string.IsNullOrWhiteSpace(apellidos))
            throw new ArgumentException("Los apellidos son requeridos", nameof(apellidos));
        if (string.IsNullOrWhiteSpace(idCatProvincia))
            throw new ArgumentException("El IdCatProvincia no puede ser vacío", nameof(idCatProvincia));
        if (string.IsNullOrWhiteSpace(idCatCiudad))
            throw new ArgumentException("El IdCatCiudad no puede ser vacío", nameof(idCatCiudad));
        if (string.IsNullOrWhiteSpace(correoElectronico))
            throw new ArgumentException("El correo electrónico es requerido", nameof(correoElectronico));

        IdCompania = idCompania;
        IdCatTipoIdentificacion = idCatTipoIdentificacion;
        NumeroIdentificacion = numeroIdentificacion.Trim();
        Nombres = nombres.Trim();
        Apellidos = apellidos.Trim();
        IdCatProvincia = idCatProvincia;
        IdCatCiudad = idCatCiudad;
        Direccion = direccion?.Trim() ?? string.Empty;
        Telefono = telefono?.Trim() ?? string.Empty;
        Celular = celular?.Trim();
        CorreoElectronico = correoElectronico.Trim();

        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Realiza soft delete de la persona
    /// </summary>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }
}
