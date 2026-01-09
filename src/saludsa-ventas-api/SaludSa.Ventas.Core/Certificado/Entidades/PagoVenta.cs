using System;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class PagoVenta
    {
        public int Id { get; set; }
        public int IdMetodoPagos { get; set; } // FK a MetodoPago
        public int IdVentas { get; set; } // FK a Venta (relación lógica)
        public decimal Monto { get; set; }
        public DateTime FechaPago { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public DateTime? FechaEliminacion { get; set; }
        public string UsuarioCreacion { get; set; } = string.Empty;
        public string? UsuarioModificacion { get; set; }
        public string? UsuarioEliminacion { get; set; }

        // Navegación
        public MetodoPago MetodoPago { get; set; } = null!;
        public DatosFacturacion? DatosFacturacion { get; set; }
    }
}