using System;

namespace SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

/// <summary>
/// Entidad que representa una persona según el esquema Clientes_Personas
/// </summary>
public class Persona
{
    public Guid IdPersonas { get; set; }
    public Guid IdCompania { get; set; }
    public Guid IdCatTipoIdentificacion { get; set; }
    public string NumeroIdentificacion { get; set; } = string.Empty;
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public Guid IdCatProvincia { get; set; }
    public Guid IdCatCiudad { get; set; }
    public string Direccion { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string? Celular { get; set; }
    public string CorreoElectronico { get; set; } = string.Empty;
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public DateTime? FechaEliminacion { get; set; }
    public string UsuarioCreacion { get; set; } = string.Empty;
    public string? UsuarioModificacion { get; set; }
    public string? UsuarioEliminacion { get; set; }

    // Navegación
    public Cliente? Cliente { get; set; }
}
