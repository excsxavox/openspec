using System;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    /// <summary>
    /// Entidad que representa un método de pago según el esquema Ventas_MetodosPago
    /// La información específica (tarjeta, transferencia, etc.) se almacena en JSON
    /// </summary>
    public class MetodoPago
    {
        public Guid IdMetodosPago { get; set; }
        public Guid IdVentas { get; set; } // FK a Ventas_Ventas
        public string IdCatTipoMetodoPago { get; set; } = string.Empty; // Catálogo: TipoMetodoPago (TarjetaCredito, DebitoBancario, Efectivo, etc.)
        public string InformacionMetodoPago { get; set; } = string.Empty; // JSON con información específica según tipo de pago
        public string? Observaciones { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public DateTime? FechaEliminacion { get; set; }
        public string UsuarioCreacion { get; set; } = string.Empty;
        public string? UsuarioModificacion { get; set; }
        public string? UsuarioEliminacion { get; set; }

        // Navegación
        public Venta Venta { get; set; } = null!;
    }
}
