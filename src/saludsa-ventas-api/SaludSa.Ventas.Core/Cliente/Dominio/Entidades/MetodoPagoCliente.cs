using System;

namespace SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

/// <summary>
/// Entidad que representa un método de pago por cliente según el esquema Clientes_MetodosPago
/// La información específica (tarjeta, transferencia, etc.) se almacena en JSON
/// </summary>
public class MetodoPagoCliente
{
    public Guid IdMetodosPago { get; set; }
    public Guid IdClientes { get; set; } // FK a Clientes_Clientes
    public string IdCatTipoMetodoPago { get; set; } = string.Empty; // Catálogo: TipoMetodoPago
    public string InformacionMetodoPago { get; set; } = string.Empty; // JSON con información específica según tipo de pago
    public string? Observaciones { get; set; }
    public bool Activo { get; set; }
    public DateTime? FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public DateTime? FechaEliminacion { get; set; }
    public string UsuarioCreacion { get; set; } = string.Empty;
    public string? UsuarioModificacion { get; set; }
    public string? UsuarioEliminacion { get; set; }

    // Navegación
    public Cliente Cliente { get; set; } = null!;
}
