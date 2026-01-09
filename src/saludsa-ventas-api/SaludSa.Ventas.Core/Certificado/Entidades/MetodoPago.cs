using System;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class MetodoPago
    {
        public int Id { get; set; }
        public Guid IdCompania { get; set; }
        public int IdClienteTipo { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public DateTime? FechaEliminacion { get; set; }
        public string UsuarioCreacion { get; set; } = string.Empty;
        public string? UsuarioModificacion { get; set; }
        public string? UsuarioEliminacion { get; set; }

        // Navegación
        public ICollection<PagoVenta> PagoVentas { get; set; } = new List<PagoVenta>();
        public TarjetaCredito? TarjetaCredito { get; set; }
        public TransferenciaBancaria? TransferenciaBancaria { get; set; }
    }
}