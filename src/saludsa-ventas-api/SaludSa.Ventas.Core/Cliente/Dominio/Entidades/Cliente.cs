using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

/// <summary>
/// Entidad que representa un cliente según el esquema Clientes_Clientes
/// </summary>
public class Cliente : EntidadAuditable
{
    public Guid IdClientes { get; private set; }
    public Guid IdIntervinientes { get; private set; }
    public string IdCatGenero { get; private set; } = string.Empty;
    public string IdCatEstadoCivil { get; private set; } = string.Empty;
    public string IdCatNacionalidad { get; private set; } = string.Empty;
    public string IdCatProvinciaNacimiento { get; private set; } = string.Empty;
    public DateTime? FechaNacimiento { get; private set; }
    public string IdCatProvinciaResidencia { get; private set; } = string.Empty;
    public string IdCatCiudadResidencia { get; private set; } = string.Empty;
    public string IdCatOcupacion { get; private set; } = string.Empty;
    public string? NombreEmpresaTrabajo { get; private set; }
    public string? IdCatProvinciaTrabajo { get; private set; }
    public string? IdCatCiudadTrabajo { get; private set; }
    public string? TelefonoTrabajo { get; private set; }

    // Navegación
    public Interviniente Interviniente { get; private set; } = null!;
    public ICollection<Contacto> Contactos { get; private set; } = new List<Contacto>();

    // Constructor privado para Entity Framework
    private Cliente() { }

    /// <summary>
    /// Constructor para crear un nuevo cliente usando configuración
    /// </summary>
    public Cliente(
        Guid idIntervinientes,
        ClienteConfiguracion configuracion,
        string usuarioAuditoria)
    {
        if (idIntervinientes == Guid.Empty)
            throw new ArgumentException("El IdIntervinientes no puede ser vacío", nameof(idIntervinientes));
        if (configuracion == null)
            throw new ArgumentNullException(nameof(configuracion));

        ValidarConfiguracionCliente(configuracion);

        IdClientes = Guid.NewGuid();
        IdIntervinientes = idIntervinientes;
        IdCatGenero = configuracion.IdCatGenero;
        IdCatEstadoCivil = configuracion.IdCatEstadoCivil;
        IdCatNacionalidad = configuracion.IdCatNacionalidad;
        IdCatProvinciaNacimiento = configuracion.IdCatProvinciaNacimiento;
        FechaNacimiento = configuracion.FechaNacimiento;
        IdCatProvinciaResidencia = configuracion.IdCatProvinciaResidencia;
        IdCatCiudadResidencia = configuracion.IdCatCiudadResidencia;
        IdCatOcupacion = configuracion.IdCatOcupacion;
        NombreEmpresaTrabajo = configuracion.NombreEmpresaTrabajo?.Trim();
        IdCatProvinciaTrabajo = configuracion.IdCatProvinciaTrabajo;
        IdCatCiudadTrabajo = configuracion.IdCatCiudadTrabajo;
        TelefonoTrabajo = configuracion.TelefonoTrabajo?.Trim();

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Constructor para crear un nuevo cliente (mantener compatibilidad)
    /// </summary>
    [Obsolete("Use el constructor que acepta ClienteConfiguracion en su lugar. Este constructor será removido en una versión futura.")]
    public Cliente(
        Guid idIntervinientes,
        string idCatGenero,
        string idCatEstadoCivil,
        string idCatNacionalidad,
        string idCatProvinciaNacimiento,
        DateTime? fechaNacimiento,
        string idCatProvinciaResidencia,
        string idCatCiudadResidencia,
        string idCatOcupacion,
        string? nombreEmpresaTrabajo,
        string? idCatProvinciaTrabajo,
        string? idCatCiudadTrabajo,
        string? telefonoTrabajo,
        string usuarioAuditoria)
    {
        var configuracion = new ClienteConfiguracion
        {
            IdCatGenero = idCatGenero,
            IdCatEstadoCivil = idCatEstadoCivil,
            IdCatNacionalidad = idCatNacionalidad,
            IdCatProvinciaNacimiento = idCatProvinciaNacimiento,
            FechaNacimiento = fechaNacimiento,
            IdCatProvinciaResidencia = idCatProvinciaResidencia,
            IdCatCiudadResidencia = idCatCiudadResidencia,
            IdCatOcupacion = idCatOcupacion,
            NombreEmpresaTrabajo = nombreEmpresaTrabajo,
            IdCatProvinciaTrabajo = idCatProvinciaTrabajo,
            IdCatCiudadTrabajo = idCatCiudadTrabajo,
            TelefonoTrabajo = telefonoTrabajo
        };

        if (idIntervinientes == Guid.Empty)
            throw new ArgumentException("El IdIntervinientes no puede ser vacío", nameof(idIntervinientes));

        ValidarConfiguracionCliente(configuracion);

        IdClientes = Guid.NewGuid();
        IdIntervinientes = idIntervinientes;
        IdCatGenero = configuracion.IdCatGenero;
        IdCatEstadoCivil = configuracion.IdCatEstadoCivil;
        IdCatNacionalidad = configuracion.IdCatNacionalidad;
        IdCatProvinciaNacimiento = configuracion.IdCatProvinciaNacimiento;
        FechaNacimiento = configuracion.FechaNacimiento;
        IdCatProvinciaResidencia = configuracion.IdCatProvinciaResidencia;
        IdCatCiudadResidencia = configuracion.IdCatCiudadResidencia;
        IdCatOcupacion = configuracion.IdCatOcupacion;
        NombreEmpresaTrabajo = configuracion.NombreEmpresaTrabajo?.Trim();
        IdCatProvinciaTrabajo = configuracion.IdCatProvinciaTrabajo;
        IdCatCiudadTrabajo = configuracion.IdCatCiudadTrabajo;
        TelefonoTrabajo = configuracion.TelefonoTrabajo?.Trim();

        MarcarCreacion(usuarioAuditoria);
    }

    private static void ValidarConfiguracionCliente(ClienteConfiguracion configuracion)
    {
        if (string.IsNullOrWhiteSpace(configuracion.IdCatGenero))
            throw new ArgumentException("El IdCatGenero no puede ser vacío", nameof(configuracion));
        if (string.IsNullOrWhiteSpace(configuracion.IdCatEstadoCivil))
            throw new ArgumentException("El IdCatEstadoCivil no puede ser vacío", nameof(configuracion));
        if (string.IsNullOrWhiteSpace(configuracion.IdCatNacionalidad))
            throw new ArgumentException("El IdCatNacionalidad no puede ser vacío", nameof(configuracion));
        if (string.IsNullOrWhiteSpace(configuracion.IdCatProvinciaNacimiento))
            throw new ArgumentException("El IdCatProvinciaNacimiento no puede ser vacío", nameof(configuracion));
        if (string.IsNullOrWhiteSpace(configuracion.IdCatProvinciaResidencia))
            throw new ArgumentException("El IdCatProvinciaResidencia no puede ser vacío", nameof(configuracion));
        if (string.IsNullOrWhiteSpace(configuracion.IdCatCiudadResidencia))
            throw new ArgumentException("El IdCatCiudadResidencia no puede ser vacío", nameof(configuracion));
        if (string.IsNullOrWhiteSpace(configuracion.IdCatOcupacion))
            throw new ArgumentException("El IdCatOcupacion no puede ser vacío", nameof(configuracion));
    }

    /// <summary>
    /// Actualiza los datos del cliente usando configuración
    /// </summary>
    public void Actualizar(ClienteConfiguracion configuracion, string usuarioAuditoria)
    {
        if (configuracion == null)
            throw new ArgumentNullException(nameof(configuracion));

        ValidarConfiguracionCliente(configuracion);

        IdCatGenero = configuracion.IdCatGenero;
        IdCatEstadoCivil = configuracion.IdCatEstadoCivil;
        IdCatNacionalidad = configuracion.IdCatNacionalidad;
        IdCatProvinciaNacimiento = configuracion.IdCatProvinciaNacimiento;
        FechaNacimiento = configuracion.FechaNacimiento;
        IdCatProvinciaResidencia = configuracion.IdCatProvinciaResidencia;
        IdCatCiudadResidencia = configuracion.IdCatCiudadResidencia;
        IdCatOcupacion = configuracion.IdCatOcupacion;
        NombreEmpresaTrabajo = configuracion.NombreEmpresaTrabajo?.Trim();
        IdCatProvinciaTrabajo = configuracion.IdCatProvinciaTrabajo;
        IdCatCiudadTrabajo = configuracion.IdCatCiudadTrabajo;
        TelefonoTrabajo = configuracion.TelefonoTrabajo?.Trim();

        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los datos del cliente (mantener compatibilidad)
    /// </summary>
    [Obsolete("Use el método Actualizar que acepta ClienteConfiguracion en su lugar. Este método será removido en una versión futura.")]
    public void Actualizar(
        string idCatGenero,
        string idCatEstadoCivil,
        string idCatNacionalidad,
        string idCatProvinciaNacimiento,
        DateTime? fechaNacimiento,
        string idCatProvinciaResidencia,
        string idCatCiudadResidencia,
        string idCatOcupacion,
        string? nombreEmpresaTrabajo,
        string? idCatProvinciaTrabajo,
        string? idCatCiudadTrabajo,
        string? telefonoTrabajo,
        string usuarioAuditoria)
    {
        var configuracion = new ClienteConfiguracion
        {
            IdCatGenero = idCatGenero,
            IdCatEstadoCivil = idCatEstadoCivil,
            IdCatNacionalidad = idCatNacionalidad,
            IdCatProvinciaNacimiento = idCatProvinciaNacimiento,
            FechaNacimiento = fechaNacimiento,
            IdCatProvinciaResidencia = idCatProvinciaResidencia,
            IdCatCiudadResidencia = idCatCiudadResidencia,
            IdCatOcupacion = idCatOcupacion,
            NombreEmpresaTrabajo = nombreEmpresaTrabajo,
            IdCatProvinciaTrabajo = idCatProvinciaTrabajo,
            IdCatCiudadTrabajo = idCatCiudadTrabajo,
            TelefonoTrabajo = telefonoTrabajo
        };

        Actualizar(configuracion, usuarioAuditoria);
    }

    /// <summary>
    /// Realiza soft delete del cliente
    /// </summary>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    /// <summary>
    /// Configuración para crear/actualizar un cliente
    /// Agrupa los parámetros relacionados para reducir la complejidad del constructor
    /// </summary>
    public class ClienteConfiguracion
    {
        public string IdCatGenero { get; set; } = string.Empty;
        public string IdCatEstadoCivil { get; set; } = string.Empty;
        public string IdCatNacionalidad { get; set; } = string.Empty;
        public string IdCatProvinciaNacimiento { get; set; } = string.Empty;
        public DateTime? FechaNacimiento { get; set; }
        public string IdCatProvinciaResidencia { get; set; } = string.Empty;
        public string IdCatCiudadResidencia { get; set; } = string.Empty;
        public string IdCatOcupacion { get; set; } = string.Empty;
        public string? NombreEmpresaTrabajo { get; set; }
        public string? IdCatProvinciaTrabajo { get; set; }
        public string? IdCatCiudadTrabajo { get; set; }
        public string? TelefonoTrabajo { get; set; }
    }
}
