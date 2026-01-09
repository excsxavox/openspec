using System;
using System.Collections.Generic;

namespace SaludSa.Clientes.Core.Cliente.Dominio.Entidades;

/// <summary>
/// Entidad que representa un cliente según el esquema Clientes_Clientes
/// </summary>
public class Cliente
{
    public Guid IdClientes { get; set; }
    public Guid IdPersonas { get; set; }
    public Guid IdCatGenero { get; set; }
    public Guid IdCatEstadoCivil { get; set; }
    public Guid IdCatNacionalidad { get; set; }
    public Guid IdCatProvinciaNacimiento { get; set; }
    public DateTime? FechaNacimiento { get; set; }
    public Guid IdCatProvinciaResidencia { get; set; }
    public Guid IdCatCiudadResidencia { get; set; }
    public Guid IdCatOcupacion { get; set; }
    public string? NombreEmpresaTrabajo { get; set; }
    public Guid? IdCatProvinciaTrabajo { get; set; }
    public Guid? IdCatCiudadTrabajo { get; set; }
    public string? TelefonoTrabajo { get; set; }
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public DateTime? FechaEliminacion { get; set; }
    public string UsuarioCreacion { get; set; } = string.Empty;
    public string? UsuarioModificacion { get; set; }
    public string? UsuarioEliminacion { get; set; }

    // Navegación
    public Persona Persona { get; set; } = null!;
    public ICollection<Contacto> Contactos { get; set; } = new List<Contacto>();
}
