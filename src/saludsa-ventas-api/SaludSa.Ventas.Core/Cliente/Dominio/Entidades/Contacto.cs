using System;

namespace SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

/// <summary>
/// Entidad que representa un contacto según el esquema Clientes_Contactos
/// </summary>
public class Contacto
{
    public Guid IdContactos { get; set; }
    public Guid IdClientes { get; set; }
    public string Identificacion { get; set; } = string.Empty;
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string Telefono1 { get; set; } = string.Empty;
    public string? Telefono2 { get; set; }
    public string? Telefono3 { get; set; }
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public DateTime? FechaEliminacion { get; set; }
    public string UsuarioCreacion { get; set; } = string.Empty;
    public string? UsuarioModificacion { get; set; }
    public string? UsuarioEliminacion { get; set; }

    // Navegación
    public Cliente Cliente { get; set; } = null!;
}
