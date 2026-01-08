using System;
using System.Collections.Generic;
using System.Text;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class Venta
    {
        public int Id { get; set; }

        public int ContratanteId { get; set; }
        public int UsuarioId { get; set; }
        public int PlanVentaId { get; set; }

        public DateTime Fecha { get; set; }
        public decimal Monto { get; set; }

        // Campos adicionales según modelo MMD
        public string Estado { get; set; } = "PENDIENTE";
        public DateTime? FechaModificacion { get; set; }
        public string? UsuarioModificacion { get; set; }
        public bool Activo { get; set; } = true;

        public Contratante Contratante { get; set; }
        public Usuario Usuario { get; set; }
        public PlanVenta PlanVenta { get; set; }

        public ICollection<Beneficiario> Beneficiarios { get; set; }
        public MetodoPago MetodoPago { get; set; }
        public Certificacion Certificacion { get; set; }
    }

}
