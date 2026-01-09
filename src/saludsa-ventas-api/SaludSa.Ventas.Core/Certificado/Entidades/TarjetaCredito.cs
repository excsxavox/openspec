using System;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class TarjetaCredito
    {
        public int Id { get; set; }
        public int IdMetodoPagos { get; set; } // FK a MetodoPago
        public string NumeroTarjeta { get; set; } = string.Empty;
        public string TitularTarjeta { get; set; } = string.Empty;
        public string FechaExpiracion { get; set; } = string.Empty;
        public string TipoTarjeta { get; set; } = string.Empty;
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public DateTime? FechaEliminacion { get; set; }
        public string UsuarioCreacion { get; set; } = string.Empty;
        public string? UsuarioModificacion { get; set; }
        public string? UsuarioEliminacion { get; set; }

        // Navegación
        public MetodoPago MetodoPago { get; set; } = null!;
    }
}