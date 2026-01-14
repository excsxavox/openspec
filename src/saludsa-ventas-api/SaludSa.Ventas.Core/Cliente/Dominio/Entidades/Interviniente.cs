using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

/// <summary>
/// Entidad que representa un interviniente según el esquema Clientes_Intervinientes
/// (Renombrado de Personas para mejor entendimiento de negocio)
/// </summary>
public class Interviniente : EntidadAuditable
{
    public Guid IdIntervinientes { get; private set; }
    public Guid IdCompania { get; private set; }
    public string IdCatTipoIdentificacion { get; private set; } = string.Empty;
    public string? NumeroIdentificacion { get; private set; }  // Nullable para permitir empresas
    public string? Nombres { get; private set; }  // Nullable para permitir empresas
    public string? Apellidos { get; private set; }  // Nullable para permitir empresas
    public string? RazonSocial { get; private set; } // Para empresas
    public string? NombreComercial { get; private set; } // Para empresas
    public string? GiroNegocio { get; private set; } // Para empresas
    public string IdCatProvincia { get; private set; } = string.Empty;
    public string IdCatCiudad { get; private set; } = string.Empty;
    public string Direccion { get; private set; } = string.Empty;
    public string Telefono { get; private set; } = string.Empty;
    public string? Celular { get; private set; }
    public string CorreoElectronico { get; private set; } = string.Empty;

    // Navegación
    public Cliente? Cliente { get; private set; }

    // Constructor privado para Entity Framework
    private Interviniente() { }

    /// <summary>
    /// Constructor para crear un nuevo interviniente
    /// </summary>
    public Interviniente(
        Guid idCompania,
        string idCatTipoIdentificacion,
        string? numeroIdentificacion,
        string? nombres,
        string? apellidos,
        string idCatProvincia,
        string idCatCiudad,
        string direccion,
        string telefono,
        string correoElectronico,
        string usuarioAuditoria,
        string? razonSocial = null,
        string? nombreComercial = null,
        string? giroNegocio = null,
        string? celular = null)
    {
        if (idCompania == Guid.Empty)
            throw new ArgumentException("El IdCompania no puede ser vacío", nameof(idCompania));
        if (string.IsNullOrWhiteSpace(idCatTipoIdentificacion))
            throw new ArgumentException("El IdCatTipoIdentificacion no puede ser vacío", nameof(idCatTipoIdentificacion));
        
        // Validación: Debe tener al menos NumeroIdentificacion O RazonSocial (para empresas)
        if (string.IsNullOrWhiteSpace(numeroIdentificacion) && string.IsNullOrWhiteSpace(razonSocial))
            throw new ArgumentException("Debe proporcionar al menos el número de identificación o la razón social", nameof(numeroIdentificacion));
        
        // Validación: Si es persona natural, debe tener nombres y apellidos
        // Si es empresa, debe tener razón social
        if (string.IsNullOrWhiteSpace(razonSocial))
        {
            if (string.IsNullOrWhiteSpace(nombres))
                throw new ArgumentException("Los nombres son requeridos para personas naturales", nameof(nombres));
            if (string.IsNullOrWhiteSpace(apellidos))
                throw new ArgumentException("Los apellidos son requeridos para personas naturales", nameof(apellidos));
        }
        if (string.IsNullOrWhiteSpace(idCatProvincia))
            throw new ArgumentException("El IdCatProvincia no puede ser vacío", nameof(idCatProvincia));
        if (string.IsNullOrWhiteSpace(idCatCiudad))
            throw new ArgumentException("El IdCatCiudad no puede ser vacío", nameof(idCatCiudad));
        if (string.IsNullOrWhiteSpace(correoElectronico))
            throw new ArgumentException("El correo electrónico es requerido", nameof(correoElectronico));

        IdIntervinientes = Guid.NewGuid();
        IdCompania = idCompania;
        IdCatTipoIdentificacion = idCatTipoIdentificacion;
        NumeroIdentificacion = numeroIdentificacion?.Trim();
        Nombres = nombres?.Trim();
        Apellidos = apellidos?.Trim();
        RazonSocial = razonSocial?.Trim();
        NombreComercial = nombreComercial?.Trim();
        GiroNegocio = giroNegocio?.Trim();
        IdCatProvincia = idCatProvincia;
        IdCatCiudad = idCatCiudad;
        Direccion = direccion?.Trim() ?? string.Empty;
        Telefono = telefono?.Trim() ?? string.Empty;
        Celular = celular?.Trim();
        CorreoElectronico = correoElectronico.Trim();

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los datos del interviniente
    /// </summary>
    public void Actualizar(
        Guid idCompania,
        string idCatTipoIdentificacion,
        string? numeroIdentificacion,
        string? nombres,
        string? apellidos,
        string idCatProvincia,
        string idCatCiudad,
        string direccion,
        string telefono,
        string correoElectronico,
        string usuarioAuditoria,
        string? razonSocial = null,
        string? nombreComercial = null,
        string? giroNegocio = null,
        string? celular = null)
    {
        if (idCompania == Guid.Empty)
            throw new ArgumentException("El IdCompania no puede ser vacío", nameof(idCompania));
        if (string.IsNullOrWhiteSpace(idCatTipoIdentificacion))
            throw new ArgumentException("El IdCatTipoIdentificacion no puede ser vacío", nameof(idCatTipoIdentificacion));
        
        // Validación: Debe tener al menos NumeroIdentificacion O RazonSocial (para empresas)
        if (string.IsNullOrWhiteSpace(numeroIdentificacion) && string.IsNullOrWhiteSpace(razonSocial))
            throw new ArgumentException("Debe proporcionar al menos el número de identificación o la razón social", nameof(numeroIdentificacion));
        
        // Validación: Si es persona natural, debe tener nombres y apellidos
        // Si es empresa, debe tener razón social
        if (string.IsNullOrWhiteSpace(razonSocial))
        {
            if (string.IsNullOrWhiteSpace(nombres))
                throw new ArgumentException("Los nombres son requeridos para personas naturales", nameof(nombres));
            if (string.IsNullOrWhiteSpace(apellidos))
                throw new ArgumentException("Los apellidos son requeridos para personas naturales", nameof(apellidos));
        }
        if (string.IsNullOrWhiteSpace(idCatProvincia))
            throw new ArgumentException("El IdCatProvincia no puede ser vacío", nameof(idCatProvincia));
        if (string.IsNullOrWhiteSpace(idCatCiudad))
            throw new ArgumentException("El IdCatCiudad no puede ser vacío", nameof(idCatCiudad));
        if (string.IsNullOrWhiteSpace(correoElectronico))
            throw new ArgumentException("El correo electrónico es requerido", nameof(correoElectronico));

        IdCompania = idCompania;
        IdCatTipoIdentificacion = idCatTipoIdentificacion;
        NumeroIdentificacion = numeroIdentificacion?.Trim();
        Nombres = nombres?.Trim();
        Apellidos = apellidos?.Trim();
        RazonSocial = razonSocial?.Trim();
        NombreComercial = nombreComercial?.Trim();
        GiroNegocio = giroNegocio?.Trim();
        IdCatProvincia = idCatProvincia;
        IdCatCiudad = idCatCiudad;
        Direccion = direccion?.Trim() ?? string.Empty;
        Telefono = telefono?.Trim() ?? string.Empty;
        Celular = celular?.Trim();
        CorreoElectronico = correoElectronico.Trim();

        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Realiza soft delete del interviniente
    /// </summary>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }
}
