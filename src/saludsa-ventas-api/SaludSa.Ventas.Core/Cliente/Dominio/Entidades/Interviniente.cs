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
    string? IdCatProvincia,
    string? IdCatCiudad,
    string Direccion,
    string? RazonSocial = null,
    string? NombreComercial = null,
    string? GiroNegocio = null,
    string? Telefono = null,
    string? CorreoElectronico = null,
    string? Celular = null,
    int? IdAffinity = null,
    DateTime? FechaFallecimiento = null);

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
    public string? IdCatProvincia { get; private set; }
    public string? IdCatCiudad { get; private set; }
    public string Direccion { get; private set; } = string.Empty;
    public string Telefono { get; private set; } = string.Empty;
    public string? Celular { get; private set; }
    public string CorreoElectronico { get; private set; } = string.Empty;
    public int? IdAffinity { get; private set; }

    /// <summary>
    /// Fecha de fallecimiento del interviniente (persona natural), si aplica.
    /// </summary>
    public DateTime? FechaFallecimiento { get; private set; }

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
        IdCatProvincia = datos.IdCatProvincia?.Trim();
        IdCatCiudad = datos.IdCatCiudad?.Trim();
        Direccion = datos.Direccion?.Trim() ?? string.Empty;
        Telefono = datos.Telefono?.Trim() ?? string.Empty;
        Celular = datos.Celular?.Trim();
        CorreoElectronico = datos.CorreoElectronico?.Trim() ?? string.Empty;
        IdAffinity = datos.IdAffinity;
        FechaFallecimiento = datos.FechaFallecimiento;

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
        IdCatProvincia = datos.IdCatProvincia?.Trim();
        IdCatCiudad = datos.IdCatCiudad?.Trim();
        Direccion = datos.Direccion?.Trim() ?? string.Empty;
        Telefono = datos.Telefono?.Trim() ?? string.Empty;
        Celular = datos.Celular?.Trim();
        CorreoElectronico = datos.CorreoElectronico?.Trim() ?? string.Empty;
        IdAffinity = datos.IdAffinity;
        FechaFallecimiento = datos.FechaFallecimiento;

        MarcarModificacion(usuarioAuditoria);
    }

    private static void ValidarDatos(DatosInterviniente datos)
    {
        // TODOS LOS CAMPOS SON OPCIONALES - NO SE VALIDAN
        // Solo se valida IdCompania porque es necesario para la entidad
        if (datos.IdCompania == Guid.Empty)
            throw new ArgumentException("El IdCompania no puede ser vacío", nameof(datos));
    }

    /// <summary>
    /// Realiza soft delete del interviniente
    /// </summary>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }
}
