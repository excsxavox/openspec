using System;
using System.Collections.Generic;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class PlanVenta
    {
        public int Id { get; set; }
        public int IdVentas { get; set; } // FK a Venta
        public int IdGrupoProducto { get; set; }
        public int IdProducto { get; set; }
        public int IdPlan { get; set; }
        public string PeriodicidadPagoCatalogoId { get; set; } = string.Empty;
        public decimal Valor { get; set; }
        public string FormaPago { get; set; } = string.Empty;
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