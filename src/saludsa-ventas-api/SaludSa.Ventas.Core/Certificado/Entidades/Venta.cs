using System;
using System.Collections.Generic;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class Venta
    {
        public int Id { get; set; }
        public int IdVentaClientes { get; set; } // FK a VentaCliente
        public Guid IdCompania { get; set; }
        public int Estado { get; set; } // 0=Eliminada, 1=Pendiente, 2=EnProceso, 3=Aprobada, 4=Rechazada, 5=Completada, 6=Cancelada
        public bool Activo { get; set; }
        public int IdUsuarioUnico { get; set; }
        public int IdUbicacionNodo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public DateTime? FechaEliminacion { get; set; }
        public string UsuarioCreacion { get; set; } = string.Empty;
        public string? UsuarioModificacion { get; set; }
        public string? UsuarioEliminacion { get; set; }

        // Navegación
        public VentaCliente VentaCliente { get; set; } = null!;
        public ICollection<PlanVenta> PlanesVenta { get; set; } = new List<PlanVenta>();
        public Certificacion? Certificacion { get; set; }
        public ICollection<Digitalizacion> Digitalizaciones { get; set; } = new List<Digitalizacion>();
    }
}