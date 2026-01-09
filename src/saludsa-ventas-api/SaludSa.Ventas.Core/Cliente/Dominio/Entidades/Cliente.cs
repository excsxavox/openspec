using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

/// <summary>
/// Entidad que representa un cliente según el esquema Clientes_Clientes
/// </summary>
public class Cliente : EntidadAuditable
{
    public Guid IdClientes { get; private set; }
    public Guid IdPersonas { get; private set; }
    public Guid IdCatGenero { get; private set; }
    public Guid IdCatEstadoCivil { get; private set; }
    public Guid IdCatNacionalidad { get; private set; }
    public Guid IdCatProvinciaNacimiento { get; private set; }
    public DateTime FechaNacimiento { get; private set; }
    public Guid IdCatProvinciaResidencia { get; private set; }
    public Guid IdCatCiudadResidencia { get; private set; }
    public Guid IdCatOcupacion { get; private set; }
    public string? NombreEmpresaTrabajo { get; private set; }
    public Guid? IdCatProvinciaTrabajo { get; private set; }
    public Guid? IdCatCiudadTrabajo { get; private set; }
    public string? TelefonoTrabajo { get; private set; }

    // Navegación
    public Persona Persona { get; private set; } = null!;
    public ICollection<Contacto> Contactos { get; private set; } = new List<Contacto>();

    // Constructor privado para Entity Framework
    private Cliente() { }

    /// <summary>
    /// Constructor para crear un nuevo cliente
    /// </summary>
    public Cliente(
        Guid idPersonas,
        Guid idCatGenero,
        Guid idCatEstadoCivil,
        Guid idCatNacionalidad,
        Guid idCatProvinciaNacimiento,
        DateTime fechaNacimiento,
        Guid idCatProvinciaResidencia,
        Guid idCatCiudadResidencia,
        Guid idCatOcupacion,
        string? nombreEmpresaTrabajo,
        Guid? idCatProvinciaTrabajo,
        Guid? idCatCiudadTrabajo,
        string? telefonoTrabajo,
        string usuarioAuditoria)
    {
        if (idPersonas == Guid.Empty)
            throw new ArgumentException("El IdPersonas no puede ser vacío", nameof(idPersonas));
        if (idCatGenero == Guid.Empty)
            throw new ArgumentException("El IdCatGenero no puede ser vacío", nameof(idCatGenero));
        if (idCatEstadoCivil == Guid.Empty)
            throw new ArgumentException("El IdCatEstadoCivil no puede ser vacío", nameof(idCatEstadoCivil));
        if (idCatNacionalidad == Guid.Empty)
            throw new ArgumentException("El IdCatNacionalidad no puede ser vacío", nameof(idCatNacionalidad));
        if (idCatProvinciaNacimiento == Guid.Empty)
            throw new ArgumentException("El IdCatProvinciaNacimiento no puede ser vacío", nameof(idCatProvinciaNacimiento));
        if (idCatProvinciaResidencia == Guid.Empty)
            throw new ArgumentException("El IdCatProvinciaResidencia no puede ser vacío", nameof(idCatProvinciaResidencia));
        if (idCatCiudadResidencia == Guid.Empty)
            throw new ArgumentException("El IdCatCiudadResidencia no puede ser vacío", nameof(idCatCiudadResidencia));
        if (idCatOcupacion == Guid.Empty)
            throw new ArgumentException("El IdCatOcupacion no puede ser vacío", nameof(idCatOcupacion));

        IdClientes = Guid.NewGuid();
        IdPersonas = idPersonas;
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
        Guid idCatGenero,
        Guid idCatEstadoCivil,
        Guid idCatNacionalidad,
        Guid idCatProvinciaNacimiento,
        DateTime fechaNacimiento,
        Guid idCatProvinciaResidencia,
        Guid idCatCiudadResidencia,
        Guid idCatOcupacion,
        string? nombreEmpresaTrabajo,
        Guid? idCatProvinciaTrabajo,
        Guid? idCatCiudadTrabajo,
        string? telefonoTrabajo,
        string usuarioAuditoria)
    {
        if (idCatGenero == Guid.Empty)
            throw new ArgumentException("El IdCatGenero no puede ser vacío", nameof(idCatGenero));
        if (idCatEstadoCivil == Guid.Empty)
            throw new ArgumentException("El IdCatEstadoCivil no puede ser vacío", nameof(idCatEstadoCivil));
        if (idCatNacionalidad == Guid.Empty)
            throw new ArgumentException("El IdCatNacionalidad no puede ser vacío", nameof(idCatNacionalidad));
        if (idCatProvinciaNacimiento == Guid.Empty)
            throw new ArgumentException("El IdCatProvinciaNacimiento no puede ser vacío", nameof(idCatProvinciaNacimiento));
        if (idCatProvinciaResidencia == Guid.Empty)
            throw new ArgumentException("El IdCatProvinciaResidencia no puede ser vacío", nameof(idCatProvinciaResidencia));
        if (idCatCiudadResidencia == Guid.Empty)
            throw new ArgumentException("El IdCatCiudadResidencia no puede ser vacío", nameof(idCatCiudadResidencia));
        if (idCatOcupacion == Guid.Empty)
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
