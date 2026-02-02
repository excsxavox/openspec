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
    public int? IdAffinity { get; private set; }

    // Navegación
    public Interviniente Interviniente { get; private set; } = null!;
    public ICollection<Contacto> Contactos { get; private set; } = new List<Contacto>();
    public ICollection<ClienteDireccion> Direcciones { get; private set; } = new List<ClienteDireccion>();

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
        ArgumentNullException.ThrowIfNull(configuracion);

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
        IdAffinity = configuracion.IdAffinity;

        MarcarCreacion(usuarioAuditoria);
    }

    private static void ValidarConfiguracionCliente(ClienteConfiguracion configuracion)
    {
        // TODOS LOS CAMPOS SON OPCIONALES - NO SE VALIDAN
        // Se permiten valores vacíos o "NO_APLICA" para todos los campos
    }

    /// <summary>
    /// Actualiza los datos del cliente usando configuración
    /// </summary>
    public void Actualizar(ClienteConfiguracion configuracion, string usuarioAuditoria)
    {
        ArgumentNullException.ThrowIfNull(configuracion);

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
        IdAffinity = configuracion.IdAffinity;

        MarcarModificacion(usuarioAuditoria);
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
        public int? IdAffinity { get; set; }
    }
}
