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
    public DateTime FechaNacimiento { get; private set; }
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
    /// Constructor para crear un nuevo cliente
    /// </summary>
    public Cliente(
        Guid idIntervinientes,
        string idCatGenero,
        string idCatEstadoCivil,
        string idCatNacionalidad,
        string idCatProvinciaNacimiento,
        DateTime fechaNacimiento,
        string idCatProvinciaResidencia,
        string idCatCiudadResidencia,
        string idCatOcupacion,
        string? nombreEmpresaTrabajo,
        string? idCatProvinciaTrabajo,
        string? idCatCiudadTrabajo,
        string? telefonoTrabajo,
        string usuarioAuditoria)
    {
        if (idIntervinientes == Guid.Empty)
            throw new ArgumentException("El IdIntervinientes no puede ser vacío", nameof(idIntervinientes));
        if (string.IsNullOrWhiteSpace(idCatGenero))
            throw new ArgumentException("El IdCatGenero no puede ser vacío", nameof(idCatGenero));
        if (string.IsNullOrWhiteSpace(idCatEstadoCivil))
            throw new ArgumentException("El IdCatEstadoCivil no puede ser vacío", nameof(idCatEstadoCivil));
        if (string.IsNullOrWhiteSpace(idCatNacionalidad))
            throw new ArgumentException("El IdCatNacionalidad no puede ser vacío", nameof(idCatNacionalidad));
        if (string.IsNullOrWhiteSpace(idCatProvinciaNacimiento))
            throw new ArgumentException("El IdCatProvinciaNacimiento no puede ser vacío", nameof(idCatProvinciaNacimiento));
        if (string.IsNullOrWhiteSpace(idCatProvinciaResidencia))
            throw new ArgumentException("El IdCatProvinciaResidencia no puede ser vacío", nameof(idCatProvinciaResidencia));
        if (string.IsNullOrWhiteSpace(idCatCiudadResidencia))
            throw new ArgumentException("El IdCatCiudadResidencia no puede ser vacío", nameof(idCatCiudadResidencia));
        if (string.IsNullOrWhiteSpace(idCatOcupacion))
            throw new ArgumentException("El IdCatOcupacion no puede ser vacío", nameof(idCatOcupacion));

        IdClientes = Guid.NewGuid();
        IdIntervinientes = idIntervinientes;
        IdCatGenero = idCatGenero;
        IdCatEstadoCivil = idCatEstadoCivil;
        IdCatNacionalidad = idCatNacionalidad;
        IdCatProvinciaNacimiento = idCatProvinciaNacimiento;
        FechaNacimiento = fechaNacimiento;
        IdCatProvinciaResidencia = idCatProvinciaResidencia;
        IdCatCiudadResidencia = idCatCiudadResidencia;
        IdCatOcupacion = idCatOcupacion;
        NombreEmpresaTrabajo = nombreEmpresaTrabajo?.Trim();
        IdCatProvinciaTrabajo = idCatProvinciaTrabajo;
        IdCatCiudadTrabajo = idCatCiudadTrabajo;
        TelefonoTrabajo = telefonoTrabajo?.Trim();

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los datos del cliente
    /// </summary>
    public void Actualizar(
        string idCatGenero,
        string idCatEstadoCivil,
        string idCatNacionalidad,
        string idCatProvinciaNacimiento,
        DateTime fechaNacimiento,
        string idCatProvinciaResidencia,
        string idCatCiudadResidencia,
        string idCatOcupacion,
        string? nombreEmpresaTrabajo,
        string? idCatProvinciaTrabajo,
        string? idCatCiudadTrabajo,
        string? telefonoTrabajo,
        string usuarioAuditoria)
    {
        if (string.IsNullOrWhiteSpace(idCatGenero))
            throw new ArgumentException("El IdCatGenero no puede ser vacío", nameof(idCatGenero));
        if (string.IsNullOrWhiteSpace(idCatEstadoCivil))
            throw new ArgumentException("El IdCatEstadoCivil no puede ser vacío", nameof(idCatEstadoCivil));
        if (string.IsNullOrWhiteSpace(idCatNacionalidad))
            throw new ArgumentException("El IdCatNacionalidad no puede ser vacío", nameof(idCatNacionalidad));
        if (string.IsNullOrWhiteSpace(idCatProvinciaNacimiento))
            throw new ArgumentException("El IdCatProvinciaNacimiento no puede ser vacío", nameof(idCatProvinciaNacimiento));
        if (string.IsNullOrWhiteSpace(idCatProvinciaResidencia))
            throw new ArgumentException("El IdCatProvinciaResidencia no puede ser vacío", nameof(idCatProvinciaResidencia));
        if (string.IsNullOrWhiteSpace(idCatCiudadResidencia))
            throw new ArgumentException("El IdCatCiudadResidencia no puede ser vacío", nameof(idCatCiudadResidencia));
        if (string.IsNullOrWhiteSpace(idCatOcupacion))
            throw new ArgumentException("El IdCatOcupacion no puede ser vacío", nameof(idCatOcupacion));

        IdCatGenero = idCatGenero;
        IdCatEstadoCivil = idCatEstadoCivil;
        IdCatNacionalidad = idCatNacionalidad;
        IdCatProvinciaNacimiento = idCatProvinciaNacimiento;
        FechaNacimiento = fechaNacimiento;
        IdCatProvinciaResidencia = idCatProvinciaResidencia;
        IdCatCiudadResidencia = idCatCiudadResidencia;
        IdCatOcupacion = idCatOcupacion;
        NombreEmpresaTrabajo = nombreEmpresaTrabajo?.Trim();
        IdCatProvinciaTrabajo = idCatProvinciaTrabajo;
        IdCatCiudadTrabajo = idCatCiudadTrabajo;
        TelefonoTrabajo = telefonoTrabajo?.Trim();

        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Realiza soft delete del cliente
    /// </summary>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }
}
