using System;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class DatosFacturacion
    {
        public int Id { get; set; }
        public int IdVentas { get; set; } // FK a Venta (relación lógica)
        public int IdPagoVentas { get; set; } // FK a PagoVenta
        public string RazonSocial { get; set; } = string.Empty;
        public string NumeroIdentificacion { get; set; } = string.Empty;
        public string Direccion { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public DateTime? FechaEliminacion { get; set; }
        public string UsuarioCreacion { get; set; } = string.Empty;
        public string? UsuarioModificacion { get; set; }
        public string? UsuarioEliminacion { get; set; }

        // Navegación
        public PagoVenta PagoVenta { get; set; } = null!;
    }
}