using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

/// <summary>
/// Datos para crear o actualizar un interviniente
/// </summary>
public record DatosInterviniente(
    Guid IdCompania,
    string IdCatTipoIdentificacion,
    string? NumeroIdentificacion,
    string? Nombres,
    string? Apellidos,
    string IdCatProvincia,
    string IdCatCiudad,
    string Direccion,
    string? RazonSocial = null,
    string? NombreComercial = null,
    string? GiroNegocio = null,
    string? Telefono = null,
    string? CorreoElectronico = null,
    string? Celular = null);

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
    public Cliente? Cliente { get; }

    // Constructor privado para Entity Framework
    private Interviniente() { }

    /// <summary>
    /// Constructor para crear un nuevo interviniente
    /// </summary>
    public Interviniente(DatosInterviniente datos, string usuarioAuditoria)
    {
        ValidarDatos(datos);

        IdIntervinientes = Guid.NewGuid();
        IdCompania = datos.IdCompania;
        IdCatTipoIdentificacion = datos.IdCatTipoIdentificacion;
        NumeroIdentificacion = datos.NumeroIdentificacion?.Trim();
        Nombres = datos.Nombres?.Trim();
        Apellidos = datos.Apellidos?.Trim();
        RazonSocial = datos.RazonSocial?.Trim();
        NombreComercial = datos.NombreComercial?.Trim();
        GiroNegocio = datos.GiroNegocio?.Trim();
        IdCatProvincia = datos.IdCatProvincia;
        IdCatCiudad = datos.IdCatCiudad;
        Direccion = datos.Direccion?.Trim() ?? string.Empty;
        Telefono = datos.Telefono?.Trim() ?? string.Empty;
        Celular = datos.Celular?.Trim();
        CorreoElectronico = datos.CorreoElectronico?.Trim() ?? string.Empty;

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los datos del interviniente
    /// </summary>
    public void Actualizar(DatosInterviniente datos, string usuarioAuditoria)
    {
        ValidarDatos(datos);

        IdCompania = datos.IdCompania;
        IdCatTipoIdentificacion = datos.IdCatTipoIdentificacion;
        NumeroIdentificacion = datos.NumeroIdentificacion?.Trim();
        Nombres = datos.Nombres?.Trim();
        Apellidos = datos.Apellidos?.Trim();
        RazonSocial = datos.RazonSocial?.Trim();
        NombreComercial = datos.NombreComercial?.Trim();
        GiroNegocio = datos.GiroNegocio?.Trim();
        IdCatProvincia = datos.IdCatProvincia;
        IdCatCiudad = datos.IdCatCiudad;
        Direccion = datos.Direccion?.Trim() ?? string.Empty;
        Telefono = datos.Telefono?.Trim() ?? string.Empty;
        Celular = datos.Celular?.Trim();
        CorreoElectronico = datos.CorreoElectronico?.Trim() ?? string.Empty;

        MarcarModificacion(usuarioAuditoria);
    }

    private static void ValidarDatos(DatosInterviniente datos)
    {
        if (datos.IdCompania == Guid.Empty)
            throw new ArgumentException("El IdCompania no puede ser vacío", nameof(datos));
        if (string.IsNullOrWhiteSpace(datos.IdCatTipoIdentificacion))
            throw new ArgumentException("El IdCatTipoIdentificacion no puede ser vacío", nameof(datos));
        
        // Validación: Debe tener al menos NumeroIdentificacion O RazonSocial (para empresas)
        if (string.IsNullOrWhiteSpace(datos.NumeroIdentificacion) && string.IsNullOrWhiteSpace(datos.RazonSocial))
            throw new ArgumentException("Debe proporcionar al menos el número de identificación o la razón social", nameof(datos));
        
        // Validación: Si es persona natural, debe tener nombres y apellidos
        // Si es empresa, debe tener razón social
        if (string.IsNullOrWhiteSpace(datos.RazonSocial))
        {
            if (string.IsNullOrWhiteSpace(datos.Nombres))
                throw new ArgumentException("Los nombres son requeridos para personas naturales", nameof(datos));
            if (string.IsNullOrWhiteSpace(datos.Apellidos))
                throw new ArgumentException("Los apellidos son requeridos para personas naturales", nameof(datos));
        }
        if (string.IsNullOrWhiteSpace(datos.IdCatProvincia))
            throw new ArgumentException("El IdCatProvincia no puede ser vacío", nameof(datos));
        if (string.IsNullOrWhiteSpace(datos.IdCatCiudad))
            throw new ArgumentException("El IdCatCiudad no puede ser vacío", nameof(datos));
        // Telefono y CorreoElectronico son opcionales - no se validan como obligatorios
    }

    /// <summary>
    /// Realiza soft delete del interviniente
    /// </summary>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }
}
